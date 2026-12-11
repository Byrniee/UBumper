using Moq;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class PatchNotificationViewModelTests
{
    private readonly DesktopMocks _mocks = new();
    private readonly PatchUpdate _update = Update("6000.3.30f1", "Alpha", "Beta");

    [Fact]
    public void OpenCommand_OpensTheMainWindowAtTheUpdateAndCloses_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        popup.OpenCommand.Execute(null);

        // Assert
        _mocks.MainWindow.Verify(launcher => launcher.Show(_update.Target, null), Times.Once);
        Assert.Equal([NotificationOutcome.Dismissed], outcomes);
        _mocks.Snooze.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemindLaterCommand_SnoozesUntilTomorrowAndResolves_WhenClicked()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        List<NotificationOutcome> outcomes = [];
        popup.Closed += (_, e) => outcomes.Add(e.Outcome);

        // Act
        await popup.RemindLaterCommand.ExecuteAsync(null);

        // Assert
        _mocks.Snooze.Verify(handler => handler.HandleAsync(new SnoozeUpdateRequest(_update.Target, SnoozeDuration.Tomorrow), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal([NotificationOutcome.Resolved], outcomes);
        _mocks.MainWindow.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemindLaterCommand_ShowsTheErrorAndStaysOpen_WhenTheSnoozeFails()
    {
        // Arrange
        _mocks.Snooze
            .Setup(handler => handler.HandleAsync(It.IsAny<SnoozeUpdateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<SnoozeUpdateResponse>.Failure(ErrorKind.Failed, "disk full"));
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);
        bool closed = false;
        popup.Closed += (_, _) => closed = true;

        // Act
        await popup.RemindLaterCommand.ExecuteAsync(null);

        // Assert
        Assert.False(closed);
        Assert.Equal("Could not snooze 6000.3.30f1: disk full", popup.ErrorMessage);
        Assert.False(popup.IsBusy);
    }

    [Fact]
    public void Title_SaysTheVersionIsAvailable_WhenShown()
    {
        // Arrange
        PatchNotificationViewModel popup = _mocks.Factory.CreatePatch(_update);

        // Act
        string title = popup.Title;

        // Assert
        Assert.Equal("Unity 6000.3.30f1 is available", title);
        Assert.Equal("2 of your projects use 6000.3", popup.Notification.ProjectCountText);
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
        _mocks.MainWindow.Verify(launcher => launcher.Show(It.IsAny<EditorVersion?>(), It.IsAny<ReleaseLine?>()), Times.Never);
    }
}
