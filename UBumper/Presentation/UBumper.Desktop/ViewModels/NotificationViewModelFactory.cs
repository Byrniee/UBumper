using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Services;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// Creates popup view models with the handlers they call.
/// </summary>
internal sealed class NotificationViewModelFactory : INotificationViewModelFactory
{
    private readonly IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> _snooze;
    private readonly IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> _markNotified;
    private readonly IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse> _markAppNotified;
    private readonly IMainWindowLauncher _mainWindow;
    private readonly IUrlLauncher _urlLauncher;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationViewModelFactory"/> class.
    /// </summary>
    /// <param name="snooze">Snoozes updates.</param>
    /// <param name="markNotified">Records minor notices as shown.</param>
    /// <param name="markAppNotified">Records that a U-Bumper release notice was shown.</param>
    /// <param name="mainWindow">Opens the main window.</param>
    /// <param name="urlLauncher">Opens release notes.</param>
    public NotificationViewModelFactory(
        IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> snooze,
        IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> markNotified,
        IRequestHandler<MarkAppReleaseNotifiedRequest, MarkAppReleaseNotifiedResponse> markAppNotified,
        IMainWindowLauncher mainWindow,
        IUrlLauncher urlLauncher)
    {
        _snooze = snooze;
        _markNotified = markNotified;
        _markAppNotified = markAppNotified;
        _mainWindow = mainWindow;
        _urlLauncher = urlLauncher;
    }

    /// <inheritdoc />
    public PatchNotificationViewModel CreatePatch(PatchUpdate update)
    {
        return new PatchNotificationViewModel(update, _snooze, _mainWindow, _urlLauncher);
    }

    /// <inheritdoc />
    public MinorNotificationViewModel CreateMinor(MinorReleaseNotice notice)
    {
        return new MinorNotificationViewModel(notice, _markNotified, _urlLauncher);
    }

    /// <inheritdoc />
    public AppReleaseNotificationViewModel CreateAppRelease(AvailableAppRelease release)
    {
        return new AppReleaseNotificationViewModel(release, _markAppNotified, _mainWindow, _urlLauncher);
    }
}
