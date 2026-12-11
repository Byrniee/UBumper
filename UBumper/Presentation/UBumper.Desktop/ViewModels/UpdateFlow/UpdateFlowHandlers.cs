using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// The use cases an update page of the main window calls.
/// </summary>
/// <param name="Install">Installs the editor.</param>
/// <param name="Preferences">Reads the default upgrade mode.</param>
/// <param name="FindOpenProjects">Finds the projects open in an editor.</param>
/// <param name="UpgradeProjects">Moves the projects.</param>
/// <param name="RemoveUnusedEditor">Removes the old editor.</param>
/// <param name="SetProjectPinned">Pins a project to its editor, or unpins it.</param>
/// <param name="Snooze">Hides the update for a while.</param>
/// <param name="Skip">Hides the update for good.</param>
internal sealed record UpdateFlowHandlers(
    IRequestHandler<InstallPatchRequest, InstallPatchResponse> Install,
    IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> Preferences,
    IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse> FindOpenProjects,
    IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse> UpgradeProjects,
    IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse> RemoveUnusedEditor,
    IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse> SetProjectPinned,
    IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> Snooze,
    IRequestHandler<SkipVersionRequest, SkipVersionResponse> Skip);
