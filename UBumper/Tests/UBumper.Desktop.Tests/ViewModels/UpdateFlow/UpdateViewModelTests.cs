using Moq;
using UBumper.Abstractions.Editors.InstallPatch;
using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.UpdateFlow;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels.UpdateFlow;

public sealed class UpdateViewModelTests
{
    private readonly UpdateFlowMocks _mocks = new();
    private readonly PatchUpdate _update = Update("6000.3.30f1", "Alpha", "Beta", "Gamma");

    [Fact]
    public async Task StartCommand_InstallsThenShowsTheProjectsAllTicked_WhenTheTargetIsNotInstalled()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        Assert.Equal(UpdateStep.Install, viewModel.Step);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Projects, viewModel.Step);
        Assert.Equal(["Alpha", "Beta", "Gamma"], viewModel.Projects.Select(project => project.Title));
        Assert.All(viewModel.Projects, project => Assert.True(project.IsSelected));
        Assert.True(viewModel.UpgradeCommand.CanExecute(null));
        _mocks.Install.Verify(handler => handler.HandleAsync(It.Is<InstallPatchRequest>(request => request.Target == _update.Target && !request.AcceptLicences), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartCommand_SkipsTheInstall_WhenTheTargetIsInstalled()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update with { IsTargetInstalled = true });

        // Act
        Assert.Equal(UpdateStep.Projects, viewModel.Step);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Projects, viewModel.Step);
        Assert.Equal(3, viewModel.Projects.Count);
        _mocks.Install.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(UpgradeMode.Quick)]
    [InlineData(UpgradeMode.Full)]
    public async Task StartCommand_DefaultsEveryProjectToThePreferredMode_WhenTheProjectsShow(UpgradeMode mode)
    {
        // Arrange
        _mocks.GivenPreferences(mode);
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        await viewModel.StartCommand.ExecuteAsync(null);

        // Assert
        Assert.All(viewModel.Projects, project => Assert.Equal(mode, project.Mode));
        Assert.Equal(mode == UpgradeMode.Full, viewModel.ShowFullNote);
    }

    [Fact]
    public async Task StartCommand_ShowsAnOpenProjectUntickedAndLocked_WhenAnEditorHasItOpen()
    {
        // Arrange
        _mocks.GivenOpen(_update.Projects[1].Path);
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);
        ProjectChoiceViewModel open = viewModel.Projects[1];

        // Act
        open.IsSelected = true;

        // Assert
        Assert.True(open.IsOpen);
        Assert.False(open.CanSelect);
        Assert.False(open.IsSelected);
        Assert.False(open.IsChosen);
        Assert.True(viewModel.Projects[0].IsChosen);
    }

    [Fact]
    public async Task ShowFullNote_FollowsTheTickedProjectsModes_WhenAModeChanges()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        viewModel.Projects[2].ModeIndex = 1;
        bool afterFull = viewModel.ShowFullNote;
        viewModel.Projects[2].IsSelected = false;
        bool afterUntick = viewModel.ShowFullNote;

        // Assert
        Assert.True(afterFull);
        Assert.False(afterUntick);
    }

    [Fact]
    public async Task UpgradeCommand_IsDisabled_WhenNoProjectIsTicked()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        foreach (ProjectChoiceViewModel project in viewModel.Projects)
        {
            project.IsSelected = false;
        }

        // Assert
        Assert.False(viewModel.UpgradeCommand.CanExecute(null));
    }

    [Fact]
    public async Task StartCommand_ShowsDownloadProgress_WhileTheInstallReportsIt()
    {
        // Arrange
        List<(string Text, double Percent, bool Indeterminate)> seen = [];
        UpdateViewModel? viewModel = null;
        _mocks.Install
            .Setup(handler => handler.HandleAsync(It.IsAny<InstallPatchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((InstallPatchRequest request, CancellationToken _) =>
            {
                request.Progress!.Report(new InstallProgress(InstallPhase.Downloading, 40, "Downloading 6000.3.30f1-x86_64..."));
                seen.Add((viewModel!.InstallStatusText, viewModel.InstallPercent, viewModel.IsInstallIndeterminate));
                request.Progress.Report(new InstallProgress(InstallPhase.Installing, null, "Installing Web Build Support..."));
                seen.Add((viewModel.InstallStatusText, viewModel.InstallPercent, viewModel.IsInstallIndeterminate));
                return OperationResult<InstallPatchResponse>.Success(new InstallPatchResponse(request.Target, InstallPatchOutcome.Installed, null));
            });
        viewModel = _mocks.Create(_update);

        // Act
        await viewModel.StartCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(("Downloading 6000.3.30f1-x86_64... (40%)", 40d, false), seen[0]);
        Assert.StartsWith("Installing Web Build Support...", seen[1].Text, StringComparison.Ordinal);
        Assert.True(seen[1].Indeterminate);
    }

    [Fact]
    public async Task StartCommand_ShowsTheLicenceStepAndInstallsWithAcceptanceOnlyWhenAccepted_WhenAModuleNeedsALicence()
    {
        // Arrange
        _mocks.Install
            .Setup(handler => handler.HandleAsync(It.Is<InstallPatchRequest>(request => !request.AcceptLicences), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<InstallPatchResponse>.Failure(ErrorKind.LicenceAcceptanceRequired, "Re-run with --accept-eula."));
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        await viewModel.StartCommand.ExecuteAsync(null);
        UpdateStep before = viewModel.Step;
        await viewModel.AcceptLicencesCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Licence, before);
        Assert.Equal("Re-run with --accept-eula.", viewModel.LicenceMessage);
        Assert.Equal(UpdateStep.Projects, viewModel.Step);
        _mocks.Install.Verify(handler => handler.HandleAsync(It.Is<InstallPatchRequest>(request => request.AcceptLicences), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartCommand_StaysOnTheInstallStepWithTheErrorAndARetry_WhenTheInstallFails()
    {
        // Arrange
        _mocks.Install
            .Setup(handler => handler.HandleAsync(It.IsAny<InstallPatchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<InstallPatchResponse>.Failure(ErrorKind.CliNotFound, "The Unity CLI (unity) was not found."));
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        await viewModel.StartCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Install, viewModel.Step);
        Assert.Equal("The Unity CLI (unity) was not found.", viewModel.ErrorMessage);
        Assert.True(viewModel.RetryInstallCommand.CanExecute(null));
        Assert.Empty(viewModel.Projects);
    }

    [Fact]
    public async Task CancelCommand_CancelsTheInstall_WhenItIsRunning()
    {
        // Arrange
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _mocks.Install
            .Setup(handler => handler.HandleAsync(It.IsAny<InstallPatchRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async (InstallPatchRequest _, CancellationToken token) =>
            {
                started.SetResult();
                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                catch (OperationCanceledException)
                {
                }

                return OperationResult<InstallPatchResponse>.Failure(ErrorKind.Cancelled, "cancelled");
            });
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        Task running = viewModel.StartCommand.ExecuteAsync(null);
        await started.Task;
        Assert.Equal("Cancel", viewModel.CancelText);
        viewModel.CancelCommand.Execute(null);
        await running;

        // Assert
        Assert.Equal(UpdateStep.Install, viewModel.Step);
        Assert.Equal("The install was cancelled.", viewModel.InstallStatusText);
        Assert.True(viewModel.RetryInstallCommand.CanExecute(null));
    }

    [Fact]
    public async Task UpgradeCommand_MovesOnlyTheChosenProjectsWithTheirModes_WhenRun()
    {
        // Arrange
        _mocks.GivenOpen(_update.Projects[0].Path);
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);
        viewModel.Projects[1].ModeIndex = 1;
        UpgradeProjectsRequest? sent = null;
        _mocks.Upgrade
            .Setup(handler => handler.HandleAsync(It.IsAny<UpgradeProjectsRequest>(), It.IsAny<CancellationToken>()))
            .Callback((UpgradeProjectsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync((UpgradeProjectsRequest request, CancellationToken _) =>
                OperationResult<UpgradeProjectsResponse>.Success(new UpgradeProjectsResponse(request.Target, [], false)));

        // Act
        await viewModel.UpgradeCommand.ExecuteAsync(null);

        // Assert
        Assert.NotNull(sent);
        Assert.Equal(_update.Target, sent.Target);
        Assert.Equal(
            [("Beta", UpgradeMode.Full), ("Gamma", UpgradeMode.Quick)],
            sent.Projects.Select(item => (item.Title, item.Mode)));
    }

    [Fact]
    public async Task UpgradeCommand_ShowsEachProjectsProgressThenTheSummary_WhenTheRunEnds()
    {
        // Arrange
        _mocks.Upgrade
            .Setup(handler => handler.HandleAsync(It.IsAny<UpgradeProjectsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpgradeProjectsRequest request, CancellationToken _) =>
            {
                ProjectUpgradeOutcome[] outcomes =
                [
                    Outcome(request, 0, ProjectUpgradeStatus.Upgraded, null),
                    Outcome(request, 1, ProjectUpgradeStatus.Failed, "Compilation failed"),
                    Outcome(request, 2, ProjectUpgradeStatus.Skipped, "It is open in Unity. Close it and update it later."),
                ];
                request.Progress!.Report(outcomes[0] with { Status = ProjectUpgradeStatus.Upgrading });
                return OperationResult<UpgradeProjectsResponse>.Success(new UpgradeProjectsResponse(request.Target, outcomes, false));
            });
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        await viewModel.UpgradeCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Summary, viewModel.Step);
        Assert.Equal(["Moved (Quick)", "Failed", "Skipped"], viewModel.Progress.Select(project => project.StatusText));
        Assert.Equal(["Alpha: from 6000.3.27f2 (Quick)"], viewModel.UpgradedLines);
        Assert.Equal(["Beta: Compilation failed"], viewModel.FailedLines);
        Assert.Equal(["Gamma: It is open in Unity. Close it and update it later."], viewModel.SkippedLines);
        Assert.True(viewModel.HasUpgraded && viewModel.HasFailed && viewModel.HasSkipped);
    }

    [Fact]
    public async Task UpgradeCommand_TriesToRemoveTheReplacedAndInstalledFromEditorsOnce_WhenProjectsMoved()
    {
        // Arrange
        _mocks.Remove
            .Setup(handler => handler.HandleAsync(It.IsAny<RemoveUnusedEditorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RemoveUnusedEditorRequest request, CancellationToken _) =>
                OperationResult<RemoveUnusedEditorResponse>.Success(new RemoveUnusedEditorResponse(request.Version, false, EditorKeptReason.UsedByProjects, ["Other"], null)));
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        await viewModel.UpgradeCommand.ExecuteAsync(null);

        // Assert
        _mocks.Remove.Verify(handler => handler.HandleAsync(new RemoveUnusedEditorRequest(V("6000.3.27f2"), _update.Target), It.IsAny<CancellationToken>()), Times.Once);
        _mocks.Remove.VerifyNoOtherCalls();
        Assert.Equal(["Kept Unity 6000.3.27f2: still used by Other."], viewModel.EditorLines);
    }

    [Fact]
    public async Task UpgradeCommand_GoesBackToTheProjectsWithTheError_WhenTheRunCannotStart()
    {
        // Arrange
        _mocks.Upgrade
            .Setup(handler => handler.HandleAsync(It.IsAny<UpgradeProjectsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpgradeProjectsResponse>.Failure(ErrorKind.Failed, "editors running failed"));
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        await viewModel.UpgradeCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(UpdateStep.Projects, viewModel.Step);
        Assert.Contains("editors running failed", viewModel.ErrorMessage, StringComparison.Ordinal);
        _mocks.Remove.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelCommand_AsksTheRunToStopAfterTheCurrentProject_WhileUpgrading()
    {
        // Arrange
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken seenToken = default;
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _mocks.Upgrade
            .Setup(handler => handler.HandleAsync(It.IsAny<UpgradeProjectsRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async (UpgradeProjectsRequest request, CancellationToken token) =>
            {
                seenToken = token;
                started.SetResult();
                await release.Task;
                return OperationResult<UpgradeProjectsResponse>.Success(new UpgradeProjectsResponse(
                    request.Target,
                    [Outcome(request, 0, ProjectUpgradeStatus.Upgraded, null), Outcome(request, 1, ProjectUpgradeStatus.NotStarted, "Cancelled before it started."), Outcome(request, 2, ProjectUpgradeStatus.NotStarted, "Cancelled before it started.")],
                    true));
            });
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);

        // Act
        Task running = viewModel.UpgradeCommand.ExecuteAsync(null);
        await started.Task;
        viewModel.CancelCommand.Execute(null);
        bool cancelling = viewModel.IsCancelling;
        bool cancelled = seenToken.IsCancellationRequested;
        release.SetResult(true);
        await running;

        // Assert
        Assert.True(cancelling);
        Assert.True(cancelled);
        Assert.True(viewModel.WasCancelled);
        Assert.Equal(UpdateStep.Summary, viewModel.Step);
        Assert.Equal(2, viewModel.SkippedLines.Count);
    }

    [Fact]
    public async Task DoneCommand_ClosesAndRequestsOneUpdateCheck_WhenTheSummaryIsDone()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);
        await viewModel.UpgradeCommand.ExecuteAsync(null);
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;

        // Act
        viewModel.DoneCommand.Execute(null);
        viewModel.OnClosed();

        // Assert
        Assert.Equal(1, closeRequests);
        _mocks.Trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
    }

    [Fact]
    public async Task CancelCommand_Closes_WhenNothingIsRunning()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);
        await viewModel.StartCommand.ExecuteAsync(null);
        int closeRequests = 0;
        viewModel.CloseRequested += (_, _) => closeRequests++;

        // Act
        viewModel.CancelCommand.Execute(null);

        // Assert
        Assert.Equal("Close", viewModel.CancelText);
        Assert.Equal(1, closeRequests);
    }

    [Fact]
    public void OpenReleaseNotesCommand_OpensTheTargetsReleaseNotes_WhenClicked()
    {
        // Arrange
        UpdateViewModel viewModel = _mocks.Create(_update);

        // Act
        viewModel.OpenReleaseNotesCommand.Execute(null);

        // Assert
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(It.Is<Uri>(uri => uri.ToString().EndsWith("6000.3.30f1", StringComparison.Ordinal))), Times.Once);
    }

    private static ProjectUpgradeOutcome Outcome(UpgradeProjectsRequest request, int index, ProjectUpgradeStatus status, string? reason)
    {
        ProjectUpgradeItem item = request.Projects[index];
        return new ProjectUpgradeOutcome(index, item.Path, item.Title, item.Mode, status, V("6000.3.27f2"), reason);
    }
}
