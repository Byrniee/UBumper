using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Application.Mapping;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Application.Editors.RemoveUnusedEditor;

/// <summary>
/// Uninstalls an old editor, but only when the setting allows it and nothing still needs it: not the target, not the
/// default editor, not a version a running editor uses, and not a version any registered project's
/// <c>ProjectVersion.txt</c> records. Anything that cannot be checked keeps the editor.
/// </summary>
internal sealed class RemoveUnusedEditorHandler : IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse>
{
    private readonly IValidator<RemoveUnusedEditorRequest> _validator;
    private readonly IPreferencesStore _preferencesStore;
    private readonly IEditorCatalog _editorCatalog;
    private readonly IProjectRegistry _projectRegistry;
    private readonly IProjectVersionFile _projectVersionFile;
    private readonly IEditorInstaller _editorInstaller;
    private readonly ILogger<RemoveUnusedEditorHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveUnusedEditorHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="preferencesStore">Reads the "remove old editors" setting.</param>
    /// <param name="editorCatalog">Lists the installed editors.</param>
    /// <param name="projectRegistry">Lists the registered projects and running editors.</param>
    /// <param name="projectVersionFile">Reads each project's actual version.</param>
    /// <param name="editorInstaller">Uninstalls the editor.</param>
    /// <param name="logger">The logger.</param>
    public RemoveUnusedEditorHandler(
        IValidator<RemoveUnusedEditorRequest> validator,
        IPreferencesStore preferencesStore,
        IEditorCatalog editorCatalog,
        IProjectRegistry projectRegistry,
        IProjectVersionFile projectVersionFile,
        IEditorInstaller editorInstaller,
        ILogger<RemoveUnusedEditorHandler> logger)
    {
        _logger = logger;
        _validator = validator;
        _preferencesStore = preferencesStore;
        _editorCatalog = editorCatalog;
        _projectRegistry = projectRegistry;
        _projectVersionFile = projectVersionFile;
        _editorInstaller = editorInstaller;
    }

    /// <inheritdoc />
    public async Task<OperationResult<RemoveUnusedEditorResponse>> HandleAsync(RemoveUnusedEditorRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<RemoveUnusedEditorResponse>.Failure(validation.MapToOperationError());
        }

        EditorVersion version = request.Version;
        OperationResult<UserPreferences> preferences = await _preferencesStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!preferences.IsSuccess)
        {
            return Kept(version, EditorKeptReason.CouldNotCheck, $"The settings could not be read: {preferences.Error.Message}");
        }

        if (!preferences.Value.RemoveOldEditors)
        {
            return Kept(version, EditorKeptReason.SettingOff);
        }

        if (version == request.Target)
        {
            return Kept(version, EditorKeptReason.IsTarget);
        }

        OperationResult<IReadOnlyList<InstalledEditor>> installed = await _editorCatalog.GetInstalledEditorsAsync(cancellationToken).ConfigureAwait(false);
        if (!installed.IsSuccess)
        {
            return Kept(version, EditorKeptReason.CouldNotCheck, $"The installed editors could not be listed: {installed.Error.Message}");
        }

        InstalledEditor? editor = installed.Value.FirstOrDefault(candidate => candidate.Version == version);
        if (editor is null)
        {
            return Kept(version, EditorKeptReason.NotInstalled);
        }

        if (editor.IsDefault)
        {
            return Kept(version, EditorKeptReason.IsDefaultEditor);
        }

        OperationResult<IReadOnlyList<RunningEditor>> running = await _projectRegistry.GetRunningEditorsAsync(cancellationToken).ConfigureAwait(false);
        if (!running.IsSuccess)
        {
            return Kept(version, EditorKeptReason.CouldNotCheck, $"The running editors could not be listed: {running.Error.Message}");
        }

        if (running.Value.Any(candidate => candidate.EditorVersion == version))
        {
            return Kept(version, EditorKeptReason.InUseByRunningEditor);
        }

        if (running.Value.Any(candidate => candidate.EditorVersion is null))
        {
            return Kept(version, EditorKeptReason.CouldNotCheck, "A running Unity editor's version could not be read.");
        }

        OperationResult<IReadOnlyList<UnityProject>> projects = await _projectRegistry.GetProjectsAsync(cancellationToken).ConfigureAwait(false);
        if (!projects.IsSuccess)
        {
            return Kept(version, EditorKeptReason.CouldNotCheck, $"The registered projects could not be listed: {projects.Error.Message}");
        }

        List<string> usedBy = [];
        foreach (UnityProject project in projects.Value)
        {
            // The Hub's cached version goes stale after a Quick move, so the project's own file decides. When the
            // file cannot be read (a moved or deleted folder), the cached version is used, which errs on keeping.
            OperationResult<ProjectVersion> actual = await _projectVersionFile.ReadAsync(project.Path, cancellationToken).ConfigureAwait(false);
            EditorVersion projectVersion = actual.IsSuccess ? actual.Value.Version : project.Version;
            if (projectVersion == version)
            {
                usedBy.Add(project.Title);
            }
        }

        if (usedBy.Count > 0)
        {
            return OperationResult<RemoveUnusedEditorResponse>.Success(
                new RemoveUnusedEditorResponse(version, false, EditorKeptReason.UsedByProjects, usedBy, null));
        }

        OperationResult removed = await _editorInstaller.UninstallAsync(version, cancellationToken).ConfigureAwait(false);
        if (!removed.IsSuccess)
        {
            _logger.LogWarning(
                "Could not uninstall Unity {Version} ({Kind}, {Code}): {Message}",
                version,
                removed.Error.Kind,
                removed.Error.Code,
                removed.Error.Message);
            return Kept(version, EditorKeptReason.UninstallFailed, removed.Error.Message);
        }

        _logger.LogInformation("Uninstalled Unity {Version}", version);
        return OperationResult<RemoveUnusedEditorResponse>.Success(new RemoveUnusedEditorResponse(version, true, null, [], null));
    }

    private static OperationResult<RemoveUnusedEditorResponse> Kept(EditorVersion version, EditorKeptReason reason, string? detail = null)
    {
        return OperationResult<RemoveUnusedEditorResponse>.Success(new RemoveUnusedEditorResponse(version, false, reason, [], detail));
    }
}
