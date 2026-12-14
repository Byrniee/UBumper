using Moq;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using static UBumper.Desktop.Tests.TestSupport.AppReleaseData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class AppReleaseTrayTests
{
    private readonly DesktopMocks _mocks = new();

    [Fact]
    public void AppReleaseChecked_AddsAMenuItemAndAPopup_WhenThereIsANewRelease()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.AppReleaseChecked(new CheckForAppReleaseResponse(Release(), true));

        // Assert
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "U-Bumper 1.1.0 is available");
        Assert.IsType<AppReleaseNotificationViewModel>(tray.Notifications.Current);
    }

    [Fact]
    public void AppReleaseChecked_AddsNoPopup_WhenItWasAlreadyAnnounced()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();

        // Act
        tray.AppReleaseChecked(new CheckForAppReleaseResponse(Release(), false));

        // Assert
        Assert.Contains(tray.MenuEntries, entry => entry.Header == "U-Bumper 1.1.0 is available");
        Assert.Null(tray.Notifications.Current);
    }

    [Fact]
    public void AppReleaseChecked_RemovesTheItemAndPopup_WhenNothingIsNewerAnyMore()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.AppReleaseChecked(new CheckForAppReleaseResponse(Release(), true));

        // Act
        tray.AppReleaseChecked(new CheckForAppReleaseResponse(null, false));

        // Assert
        Assert.DoesNotContain(tray.MenuEntries, entry => entry.Header.Contains("is available", StringComparison.Ordinal));
        Assert.Null(tray.Notifications.Current);
    }

    [Fact]
    public void OpenCommand_OpensTheWindowOnTheReleaseAndCloses_WhenThePopupIsOpened()
    {
        // Arrange
        TrayViewModel tray = _mocks.CreateTray();
        tray.AppReleaseChecked(new CheckForAppReleaseResponse(Release(), true));
        AppReleaseNotificationViewModel popup = Assert.IsType<AppReleaseNotificationViewModel>(tray.Notifications.Current);

        // Act
        popup.OpenCommand.Execute(null);

        // Assert
        _mocks.MainWindow.Verify(window => window.ShowAppRelease(), Times.Once);
        Assert.Null(tray.Notifications.Current);
    }
}
