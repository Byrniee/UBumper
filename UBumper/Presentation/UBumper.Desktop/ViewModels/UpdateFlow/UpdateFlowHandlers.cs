using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.UpgradeProjects;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// The use cases the Update window calls.
/// </summary>
/// <param name="Install">Installs the editor.</param>
/// <param name="Preferences">Reads the default upgrade mode.</param>
/// <param name="FindOpenProjects">Finds the projects open in an editor.</param>
/// <param name="UpgradeProjects">Moves the projects.</param>
/// <param name="RemoveUnusedEditor">Removes the old editor.</param>
internal sealed record UpdateFlowHandlers(
    IRequestHandler<InstallPatchRequest, InstallPatchResponse> Install,
    IRequestHandler<GetPreferencesRequest, GetPreferencesResponse> Preferences,
    IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse> FindOpenProjects,
    IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse> UpgradeProjects,
    IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse> RemoveUnusedEditor);
