using Moq;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using UBumper.Domain.Results;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class PatchNotificationViewModelTests
{
    private readonly DesktopMocks _mocks = new();
    private readonly PatchUpdate _update = Update("6000.3.30f1", "Alpha", "Beta");

    [Fact]
    public async Task InstallCommand_StartsTheUpdateFlowAndCloses_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        await popup.InstallCommand.ExecuteAsync(null);

        // Assert
        _mocks.UpdateFlow.Verify(launcher => launcher.LaunchAsync(_update, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal([NotificationOutcome.Dismissed], outcomes);
        _mocks.Snooze.VerifyNoOtherCalls();
        _mocks.Skip.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(SnoozeDuration.OneHour)]
    [InlineData(SnoozeDuration.Tonight)]
    [InlineData(SnoozeDuration.Tomorrow)]
    public async Task SnoozeCommand_CallsSnoozeUpdateAndResolves_WhenAChoiceIsPicked(SnoozeDuration duration)
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        await popup.SnoozeCommand.ExecuteAsync(duration);

        // Assert
        _mocks.Snooze.Verify(handler => handler.HandleAsync(new SnoozeUpdateRequest(_update.Target, duration), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal([NotificationOutcome.Resolved], outcomes);
    }

    [Fact]
    public async Task SkipCommand_CallsSkipVersionAndResolves_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        await popup.SkipCommand.ExecuteAsync(null);

        // Assert
        _mocks.Skip.Verify(handler => handler.HandleAsync(new SkipVersionRequest(_update.Target), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal([NotificationOutcome.Resolved], outcomes);
    }

    [Fact]
    public async Task SkipCommand_ShowsTheErrorAndStaysOpen_WhenSkipVersionFails()
    {
        // Arrange
        _mocks.Skip
            .Setup(handler => handler.HandleAsync(It.IsAny<SkipVersionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<SkipVersionResponse>.Failure(ErrorKind.Failed, "disk full"));
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        bool closed = false;
        popup.Closed += (_, _) => closed = true;

        // Act
        await popup.SkipCommand.ExecuteAsync(null);

        // Assert
        Assert.False(closed);
        Assert.Equal("Could not skip 6000.3.30f1: disk full", popup.ErrorMessage);
        Assert.False(popup.IsBusy);
    }

    [Fact]
    public void OpenReleaseNotesCommand_OpensTheWhatsNewPage_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);

        // Act
        popup.OpenReleaseNotesCommand.Execute(null);

        // Assert
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(new Uri("https://unity.com/releases/editor/whats-new/6000.3.30f1")), Times.Once);
    }

    [Fact]
    public void DismissCommand_ClosesWithoutCallingAnyHandler_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        popup.DismissCommand.Execute(null);

        // Assert
        Assert.Equal([NotificationOutcome.Dismissed], outcomes);
        _mocks.Snooze.VerifyNoOtherCalls();
        _mocks.Skip.VerifyNoOtherCalls();
        _mocks.UpdateFlow.VerifyNoOtherCalls();
    }
}
