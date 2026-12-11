using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Handlers;
using UBumper.Application.Mapping;
using UBumper.Domain.Editors;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Application.Editors.InstallPatch;

/// <summary>
/// Installs a patch release unless it is installed already, carrying the modules of the newest installed editor in
/// its line over, and reports progress.
/// </summary>
internal sealed class InstallPatchHandler : IRequestHandler<InstallPatchRequest, InstallPatchResponse>
{
    private readonly IValidator<InstallPatchRequest> _validator;
    private readonly IEditorCatalog _editorCatalog;
    private readonly IEditorInstaller _editorInstaller;
    private readonly ILogger<InstallPatchHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="InstallPatchHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="editorCatalog">Lists the installed editors.</param>
    /// <param name="editorInstaller">Installs the editor.</param>
    /// <param name="logger">The logger.</param>
    public InstallPatchHandler(
        IValidator<InstallPatchRequest> validator,
        IEditorCatalog editorCatalog,
        IEditorInstaller editorInstaller,
        ILogger<InstallPatchHandler> logger)
    {
        _validator = validator;
        _editorCatalog = editorCatalog;
        _editorInstaller = editorInstaller;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<OperationResult<InstallPatchResponse>> HandleAsync(InstallPatchRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<InstallPatchResponse>.Failure(validation.MapToOperationError());
        }

        EditorVersion target = request.Target;
        try
        {
            OperationResult<IReadOnlyList<InstalledEditor>> installed = await _editorCatalog.GetInstalledEditorsAsync(cancellationToken).ConfigureAwait(false);
            if (!installed.IsSuccess)
            {
                return OperationResult<InstallPatchResponse>.Failure(installed.Error);
            }

            if (installed.Value.Any(editor => editor.Version == target))
            {
                return OperationResult<InstallPatchResponse>.Success(new InstallPatchResponse(target, InstallPatchOutcome.AlreadyInstalled, null));
            }

            EditorVersion? from = request.InstalledVersion ?? installed.Value
                .Select(editor => editor.Version)
                .Where(version => version.ReleaseLine == target.ReleaseLine && version < target)
                .Max();

            request.Progress?.Report(new InstallProgress(InstallPhase.Starting, null, null));
            OperationResult result = from is null
                ? await _editorInstaller.InstallAsync(target, request.AcceptLicences, request.Progress, cancellationToken).ConfigureAwait(false)
                : await _editorInstaller.InstallLatestPatchAsync(from, request.AcceptLicences, request.Progress, cancellationToken).ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                return OperationResult<InstallPatchResponse>.Failure(result.Error);
            }

            OperationError? missing = await CheckInstalledAsync(target, cancellationToken).ConfigureAwait(false);
            return missing is null
                ? OperationResult<InstallPatchResponse>.Success(new InstallPatchResponse(target, InstallPatchOutcome.Installed, from))
                : OperationResult<InstallPatchResponse>.Failure(missing);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return OperationResult<InstallPatchResponse>.Failure(ErrorKind.Cancelled, $"The install of Unity {target} was cancelled.");
        }
    }

    private async Task<OperationError?> CheckInstalledAsync(EditorVersion target, CancellationToken cancellationToken)
    {
        // `editors upgrade` installs the newest patch in the line, which is the target unless a newer one came out
        // since the check. Make sure the target itself is there.
        OperationResult<IReadOnlyList<InstalledEditor>> after = await _editorCatalog.GetInstalledEditorsAsync(cancellationToken).ConfigureAwait(false);
        if (!after.IsSuccess)
        {
            _logger.LogWarning("Could not confirm that Unity {Target} was installed: {Message}", target, after.Error.Message);
            return null;
        }

        if (after.Value.Any(editor => editor.Version == target))
        {
            return null;
        }

        EditorVersion? newest = after.Value
            .Select(editor => editor.Version)
            .Where(version => version.ReleaseLine == target.ReleaseLine)
            .Max();
        string detail = newest is not null && newest > target ? $" Unity {newest} was installed instead, as it is newer." : string.Empty;
        return new OperationError(ErrorKind.Failed, $"The install finished, but Unity {target} is not installed.{detail}");
    }
}
