using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using UBumper.Desktop.ViewModels.Main;
using UBumper.Domain.Results;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class TrayViewModelTests
{
    private static readonly DateTimeOffset CheckedAt = new(2026, 12, 11, 14, 5, 0, TimeSpan.Zero);

    private readonly DesktopMocks _mocks = new();

    [Fact]
    public void StatusText_SaysWaiting_WhenNoCheckHasRun()
    {
        // Act
        TrayViewModel tray = _mocks.CreateTray();

        // Assert
        Assert.Equal(TrayState.Starting, tray.State);
        Assert.Equal("Waiting for the first check…", tray.StatusText);
        Assert.False(tray.HasPendingUpdates);
    }

    [Fact]
    public void StatusText_SaysChecking_WhenACheckIsRunning()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CheckStarted();

        // Assert
        Assert.Equal("Checking for updates…", tray.StatusText);
        Assert.False(Entry(tray, "Check now").IsEnabled);
    }

    [Fact]
    public void StatusText_SaysUpToDateWithTheTime_WhenTheCheckFoundNothing()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CheckCompleted(Response(), CheckedAt);

        // Assert
        Assert.Equal(TrayState.UpToDate, tray.State);
        Assert.Equal("Up to date (checked 14:05)", tray.StatusText);
        Assert.False(tray.HasPendingUpdates);
    }

    [Theory]
    [InlineData(1, "1 update available")]
    [InlineData(2, "2 updates available")]
    public void StatusText_CountsTheUpdates_WhenTheCheckFoundSome(int count, string expected)
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        List<PatchUpdate> updates = [Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")];

        // Act
        tray.CheckCompleted(Response(updates.Take(count).ToList()), CheckedAt);

        // Assert
        Assert.Equal(TrayState.UpdatesAvailable, tray.State);
        Assert.Equal(expected, tray.StatusText);
        Assert.True(tray.HasPendingUpdates);
    }

    [Fact]
    public void StatusText_SaysCliNotFound_WhenTheCliIsMissing()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CliUnavailable(new CheckCliAvailableResponse(CliAvailability.NotFound, null, new Version(1, 3)));

        // Assert
        Assert.Equal(TrayState.CliNotFound, tray.State);
        Assert.Equal("Unity CLI not found", tray.StatusText);
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "How to install the Unity CLI…");
    }

    [Fact]
    public void StatusText_SaysTooOld_WhenTheCliIsOlderThan13()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CliUnavailable(new CheckCliAvailableResponse(CliAvailability.TooOld, new Version(1, 2, 0), new Version(1, 3)));

        // Assert
        Assert.Equal(TrayState.CliTooOld, tray.State);
        Assert.Equal("Unity CLI 1.2.0 is too old (needs 1.3 or later)", tray.StatusText);
    }

    [Fact]
    public void StatusText_SaysFailed_WhenTheCheckFailed()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CheckFailed(new OperationError(ErrorKind.Timeout, "The Unity CLI did not finish."), CheckedAt);

        // Assert
        Assert.Equal(TrayState.CheckFailed, tray.State);
        Assert.Equal("Last check failed (14:05)", tray.StatusText);
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "The Unity CLI did not finish." && !entry.IsEnabled);
    }

    [Fact]
    public void MenuEntries_ListEachUpdateAndMinorNotice_WhenTheCheckFoundThem()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        PatchUpdate update = Update("6000.3.30f1", "Alpha", "Beta");
        MinorReleaseNotice minor = Minor("6000.5.1f1");

        // Act
        tray.CheckCompleted(Response([update], [minor]), CheckedAt);

        // Assert
        Assert.Equal(
            [
                "U-Bumper: 1 update available",
                string.Empty,
                "Unity 6000.3.30f1: 2 projects",
                "Unity 6000.5 is available",
                string.Empty,
                "Open U-Bumper",
                "Check now",
                "Settings…",
                string.Empty,
                "Quit U-Bumper",
            ],
            tray.MenuEntries.Select(entry => entry.Header));
        MenuEntry updateEntry = Entry(tray, "Unity 6000.3.30f1: 2 projects");
        Assert.Same(update, updateEntry.CommandParameter);
    }

    [Fact]
    public void OpenSettings_LaunchesTheSettingsWindow_WhenSettingsIsClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        MenuEntry settings = Entry(tray, "Settings…");

        // Act
        settings.Command!.Execute(null);

        // Assert
        Assert.True(settings.IsEnabled);
        _mocks.Settings.Verify(launcher => launcher.Launch(), Times.Once);
    }

    [Fact]
    public void MenuEntries_SayWhichLinesCouldNotBeChecked_WhenTheCheckHadProblems()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        UpdateCheckProblem problem = new(V("2022.3.10f1").ReleaseLine, [], new OperationError(ErrorKind.NetworkUnavailable, "offline"));

        // Act
        tray.CheckCompleted(Response(problems: [problem]), CheckedAt);

        // Assert
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "Could not check 2022.3" && entry.ToolTip == "offline");
    }

    [Fact]
    public void CheckNowCommand_AsksTheSchedulerForACheck_WhenClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        Entry(tray, "Check now").Command!.Execute(null);

        // Assert
        _mocks.Trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
        Assert.Equal("Checking for updates…", tray.StatusText);
    }

    [Fact]
    public void OpenCliHelpCommand_OpensTheHelpPage_WhenClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.CliUnavailable(new CheckCliAvailableResponse(CliAvailability.NotFound, null, new Version(1, 3)));

        // Act
        Entry(tray, "How to install the Unity CLI…").Command!.Execute(null);

        // Assert
        _mocks.UrlLauncher.Verify(launcher => launcher.Open(TrayViewModel.CliHelpPage), Times.Once);
    }

    [Fact]
    public void QuitCommand_RaisesQuitRequested_WhenClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        bool quit = false;
        tray.QuitRequested += (_, _) => quit = true;

        // Act
        Entry(tray, "Quit U-Bumper").Command!.Execute(null);

        // Assert
        Assert.True(quit);
    }

    [Fact]
    public void CheckCompleted_QueuesOnePopupPerUpdateAndNotice_WhenTheCheckFoundThem()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")], [Minor("6000.5.1f1")]), CheckedAt);

        // Assert
        Assert.Equal("patch:6000.3.30f1", tray.Notifications.Current?.Key);
        Assert.Equal(["patch:2022.3.62f3", "minor:6000.5"], tray.Notifications.Waiting.Select(notification => notification.Key));
    }

    [Fact]
    public void CheckCompleted_DropsPopupsForUpdatesNoLongerPending_WhenANewCheckFinishes()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")]), CheckedAt);

        // Act
        tray.CheckCompleted(Response([Update("2022.3.62f3", "Beta")]), CheckedAt);

        // Assert
        Assert.Equal("patch:2022.3.62f3", tray.Notifications.Current?.Key);
        Assert.Empty(tray.Notifications.Waiting);
    }

    [Fact]
    public void CheckCompleted_ShowsADismissedPopupAgain_WhenTheNextCheckStillFindsTheUpdate()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha")]), CheckedAt);
        tray.Notifications.Current!.DismissCommand.Execute(null);

        // Act
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha")]), CheckedAt);

        // Assert
        Assert.Equal("patch:6000.3.30f1", tray.Notifications.Current?.Key);
    }

    [Fact]
    public void MinorNotices_StayInTheMenu_WhenTheNextCheckNoLongerReturnsThem()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.CheckCompleted(Response(minors: [Minor("6000.5.1f1")]), CheckedAt);

        // Act
        tray.CheckCompleted(Response(), CheckedAt);

        // Assert
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "Unity 6000.5 is available");
    }

    [Fact]
    public async Task SnoozingFromThePopup_RemovesTheUpdateFromTheMenu_WhenTheSnoozeIsSaved()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha")]), CheckedAt);
        PatchNotificationViewModel popup = Assert.IsType<PatchNotificationViewModel>(tray.Notifications.Current);

        // Act
        await popup.RemindLaterCommand.ExecuteAsync(null);

        // Assert
        Assert.Null(tray.Notifications.Current);
        Assert.Empty(tray.PendingUpdates);
        Assert.False(tray.HasPendingUpdates);
        Assert.Equal("Up to date (checked 14:05)", tray.StatusText);
    }

    [Fact]
    public void ShowUpdateCommand_OpensTheMainWindowAtThatLine_WhenItsMenuItemIsClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        PatchUpdate second = Update("2022.3.62f3", "Beta");
        tray.CheckCompleted(Response([Update("6000.3.30f1", "Alpha"), second]), CheckedAt);

        // Act
        Entry(tray, "Unity 2022.3.62f3: 1 project").Command!.Execute(second);

        // Assert
        _mocks.MainWindow.Verify(launcher => launcher.Show(second.Target, null), Times.Once);
    }

    [Fact]
    public void ShowMinorNoticeCommand_OpensTheMainWindowAtThatRelease_WhenItsMenuItemIsClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        MinorReleaseNotice minor = Minor("6000.5.1f1");
        tray.CheckCompleted(Response([], [minor]), CheckedAt);

        // Act
        Entry(tray, "Unity 6000.5 is available").Command!.Execute(minor);

        // Assert
        _mocks.MainWindow.Verify(launcher => launcher.Show(null, minor.Line), Times.Once);
    }

    [Fact]
    public void OpenMainWindowCommand_OpensTheMainWindow_WhenOpenUBumperIsClicked()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        Entry(tray, "Open U-Bumper").Command!.Execute(null);

        // Assert
        _mocks.MainWindow.Verify(launcher => launcher.Show(null, null), Times.Once);
    }

    [Fact]
    public void CheckCompleted_PassesTheUpdatesToTheMainWindow_WhenTheCheckFinishes()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        PatchUpdate update = Update("6000.3.30f1", "Alpha");

        // Act
        tray.CheckCompleted(Response([update]), CheckedAt);

        // Assert
        _mocks.MainWindow.Verify(
            launcher => launcher.Refresh(It.Is<UpdatesSnapshot>(snapshot =>
                snapshot.Updates.SequenceEqual(new[] { update }) && snapshot.CheckedAt == CheckedAt && !snapshot.IsChecking)),
            Times.AtLeastOnce);
    }

    private static MenuEntry Entry(TrayViewModel tray, string header)
    {
        return Assert.Single(tray.MenuEntries, entry => entry.Header == header);
    }
}
