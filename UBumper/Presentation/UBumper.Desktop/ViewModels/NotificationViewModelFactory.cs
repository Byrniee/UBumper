using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Services;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// Creates popup view models with the handlers they call.
/// </summary>
internal sealed class NotificationViewModelFactory : INotificationViewModelFactory
{
    private readonly IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> _snooze;
    private readonly IRequestHandler<SkipVersionRequest, SkipVersionResponse> _skip;
    private readonly IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> _markNotified;
    private readonly IUpdateFlowLauncher _updateFlow;
    private readonly IUrlLauncher _urlLauncher;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationViewModelFactory"/> class.
    /// </summary>
    /// <param name="snooze">Snoozes updates.</param>
    /// <param name="skip">Skips versions.</param>
    /// <param name="markNotified">Records minor notices as shown.</param>
    /// <param name="updateFlow">Starts the install flow.</param>
    /// <param name="urlLauncher">Opens release notes.</param>
    public NotificationViewModelFactory(
        IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> snooze,
        IRequestHandler<SkipVersionRequest, SkipVersionResponse> skip,
        IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> markNotified,
        IUpdateFlowLauncher updateFlow,
        IUrlLauncher urlLauncher)
    {
        _snooze = snooze;
        _skip = skip;
        _markNotified = markNotified;
        _updateFlow = updateFlow;
        _urlLauncher = urlLauncher;
    }

    /// <inheritdoc />
    public PatchNotificationViewModel CreatePatch(PatchUpdate update)
    {
        return new PatchNotificationViewModel(update, _snooze, _skip, _updateFlow, _urlLauncher);
    }

    /// <inheritdoc />
    public MinorNotificationViewModel CreateMinor(MinorReleaseNotice notice)
    {
        return new MinorNotificationViewModel(notice, _markNotified, _urlLauncher);
    }
}
