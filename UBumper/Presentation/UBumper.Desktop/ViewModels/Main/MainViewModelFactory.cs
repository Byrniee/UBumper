using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.ViewModels.Main;

/// <summary>
/// Creates the main window's view model.
/// </summary>
internal sealed class MainViewModelFactory : IMainViewModelFactory
{
    private readonly IUpdateViewModelFactory _pages;
    private readonly IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> _markNotified;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IUpdateCheckTrigger _checkTrigger;
    private readonly ISettingsLauncher _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModelFactory"/> class.
    /// </summary>
    /// <param name="pages">Creates a release line's page.</param>
    /// <param name="markNotified">Records that a minor release was seen.</param>
    /// <param name="urlLauncher">Opens release notes.</param>
    /// <param name="checkTrigger">Starts an update check.</param>
    /// <param name="settings">Opens the settings.</param>
    public MainViewModelFactory(
        IUpdateViewModelFactory pages,
        IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> markNotified,
        IUrlLauncher urlLauncher,
        IUpdateCheckTrigger checkTrigger,
        ISettingsLauncher settings)
    {
        _pages = pages;
        _markNotified = markNotified;
        _urlLauncher = urlLauncher;
        _checkTrigger = checkTrigger;
        _settings = settings;
    }

    /// <inheritdoc />
    public MainViewModel Create()
    {
        return new MainViewModel(
            _pages,
            notice => new MinorNotificationViewModel(notice, _markNotified, _urlLauncher),
            release => new AppReleaseViewModel(release, _urlLauncher),
            _checkTrigger,
            _settings);
    }
}
