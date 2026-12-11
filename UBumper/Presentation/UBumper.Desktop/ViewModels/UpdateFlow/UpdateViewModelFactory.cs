using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Services;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// Creates <see cref="UpdateViewModel"/> instances with their services.
/// </summary>
internal sealed class UpdateViewModelFactory : IUpdateViewModelFactory
{
    private readonly UpdateFlowHandlers _handlers;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IUiDispatcher _dispatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateViewModelFactory"/> class.
    /// </summary>
    /// <param name="install">Installs the editor.</param>
    /// <param name="preferences">Reads the default upgrade mode.</param>
    /// <param name="findOpenProjects">Finds the projects open in an editor.</param>
    /// <param name="upgradeProjects">Moves the projects.</param>
    /// <param name="removeUnusedEditor">Removes the old editor.</param>
    /// <param name="checkTrigger">Starts a new update check when the window closes.</param>
    /// <param name="urlLauncher">Opens the release notes.</param>
    /// <param name="dispatcher">Runs progress reports on the UI thread.</param>
    public UpdateViewModelFactory(
        IRequestHandler<InstallPatchRequest, InstallPatchResponse> install,
        IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> preferences,
        IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse> findOpenProjects,
        IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse> upgradeProjects,
        IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse> removeUnusedEditor,
        IUpdateCheckTrigger checkTrigger,
        IUrlLauncher urlLauncher,
        IUiDispatcher dispatcher)
    {
        _handlers = new UpdateFlowHandlers(install, preferences, findOpenProjects, upgradeProjects, removeUnusedEditor);
        _checkTrigger = checkTrigger;
        _urlLauncher = urlLauncher;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public UpdateViewModel Create(PatchUpdate update)
    {
        return new UpdateViewModel(update, _handlers, _checkTrigger, _urlLauncher, _dispatcher);
    }
}
