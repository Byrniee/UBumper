using Moq;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Projects.FindOpenProjects;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.ViewModels.UpdateFlow;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// The mocked use cases the Update window calls, with successful defaults: the install upgrades from 6000.3.27f2,
/// nothing is open, every project moves from 6000.3.27f2, and old editors are removed.
/// </summary>
internal sealed class UpdateFlowMocks
{
    public UpdateFlowMocks()
    {
        Install
            .Setup(handler => handler.HandleAsync(It.IsAny<InstallPatchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((InstallPatchRequest request, CancellationToken _) =>
                OperationResult<InstallPatchResponse>.Success(new InstallPatchResponse(request.Target, InstallPatchOutcome.Installed, EditorVersion.Parse("6000.3.27f2"))));
        GivenPreferences(UpgradeMode.Quick);
        GivenOpen();
        Upgrade
            .Setup(handler => handler.HandleAsync(It.IsAny<UpgradeProjectsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpgradeProjectsRequest request, CancellationToken _) =>
            {
                List<ProjectUpgradeOutcome> outcomes = request.Projects
                    .Select((item, index) => new ProjectUpgradeOutcome(index, item.Path, item.Title, item.Mode, ProjectUpgradeStatus.Upgraded, EditorVersion.Parse("6000.3.27f2"), null))
                    .ToList();
                foreach (ProjectUpgradeOutcome outcome in outcomes)
                {
                    request.Progress?.Report(outcome);
                }

                return OperationResult<UpgradeProjectsResponse>.Success(new UpgradeProjectsResponse(request.Target, outcomes, false));
            });
        Remove
            .Setup(handler => handler.HandleAsync(It.IsAny<RemoveUnusedEditorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemoveUnusedEditorRequest request, CancellationToken _) =>
                OperationResult<RemoveUnusedEditorResponse>.Success(new RemoveUnusedEditorResponse(request.Version, true, null, [], null)));
        SetPinned
            .Setup(handler => handler.HandleAsync(It.IsAny<SetProjectPinnedRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SetProjectPinnedRequest request, CancellationToken _) =>
                OperationResult<SetProjectPinnedResponse>.Success(new SetProjectPinnedResponse(request.ProjectPath, request.IsPinned)));
        Snooze
            .Setup(handler => handler.HandleAsync(It.IsAny<SnoozeUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SnoozeUpdateRequest request, CancellationToken _) =>
                OperationResult<SnoozeUpdateResponse>.Success(new SnoozeUpdateResponse(request.Target, DateTimeOffset.UnixEpoch)));
        Skip
            .Setup(handler => handler.HandleAsync(It.IsAny<SkipVersionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SkipVersionRequest request, CancellationToken _) =>
                OperationResult<SkipVersionResponse>.Success(new SkipVersionResponse(request.Version)));
        UrlLauncher.Setup(launcher => launcher.Open(It.IsAny<Uri>())).Returns(true);
        Trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
    }

    public Mock<IRequestHandler<InstallPatchRequest, InstallPatchResponse>> Install { get; } = new();

    public Mock<IRequestHandler<GetPreferencesRequest, GetPreferencesResponse>> Preferences { get; } = new();

    public Mock<IRequestHandler<FindOpenProjectsRequest, FindOpenProjectsResponse>> FindOpen { get; } = new();

    public Mock<IRequestHandler<UpgradeProjectsRequest, UpgradeProjectsResponse>> Upgrade { get; } = new();

    public Mock<IRequestHandler<RemoveUnusedEditorRequest, RemoveUnusedEditorResponse>> Remove { get; } = new();

    public Mock<IRequestHandler<SetProjectPinnedRequest, SetProjectPinnedResponse>> SetPinned { get; } = new();

    public Mock<IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse>> Snooze { get; } = new();

    public Mock<IRequestHandler<SkipVersionRequest, SkipVersionResponse>> Skip { get; } = new();

    public Mock<IUpdateCheckTrigger> Trigger { get; } = new();

    public Mock<IUrlLauncher> UrlLauncher { get; } = new();

    public UpdateViewModelFactory Factory => new(
        Install.Object,
        Preferences.Object,
        FindOpen.Object,
        Upgrade.Object,
        Remove.Object,
        SetPinned.Object,
        Snooze.Object,
        Skip.Object,
        Trigger.Object,
        UrlLauncher.Object,
        new InlineDispatcher());

    public UpdateViewModel Create(PatchUpdate update)
    {
        return Factory.Create(update);
    }

    public void GivenPreferences(UpgradeMode mode, bool removeOldEditors = true)
    {
        Preferences
            .Setup(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<GetPreferencesResponse>.Success(new GetPreferencesResponse(UserPreferences.Default with { DefaultUpgradeMode = mode, RemoveOldEditors = removeOldEditors })));
    }

    public void GivenOpen(params string[] paths)
    {
        FindOpen
            .Setup(handler => handler.HandleAsync(It.IsAny<FindOpenProjectsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<FindOpenProjectsResponse>.Success(new FindOpenProjectsResponse(paths)));
    }
}
