using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Notifications;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The popup for a new minor release: Release notes and OK. Once on screen it records the notice as shown, so
/// later checks do not announce it again.
/// </summary>
internal sealed partial class MinorNotificationViewModel : NotificationViewModel
{
    private readonly IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> _markNotified;
    private bool _isMarked;

    /// <summary>
    /// Initializes a new instance of the <see cref="MinorNotificationViewModel"/> class.
    /// </summary>
    /// <param name="notice">The notice to show.</param>
    /// <param name="markNotified">Records the notice as shown.</param>
    /// <param name="urlLauncher">Opens the release notes.</param>
    public MinorNotificationViewModel(
        MinorReleaseNotice notice,
        IRequestHandler<MarkMinorReleaseNotifiedRequest, MarkMinorReleaseNotifiedResponse> markNotified,
        IUrlLauncher urlLauncher)
        : base(urlLauncher)
    {
        Notice = notice;
        Notification = notice.MapToMinorNotification();
        _markNotified = markNotified;
    }

    /// <summary>
    /// Gets the notice shown.
    /// </summary>
    public MinorReleaseNotice Notice { get; }

    /// <summary>
    /// Gets the popup text.
    /// </summary>
    public MinorNotification Notification { get; }

    /// <inheritdoc />
    public override string Key => KeyFor(Notice);

    /// <inheritdoc />
    public override string Title => Notification.Title;

    /// <inheritdoc />
    public override string MenuHeader => Notification.MenuHeader;

    /// <inheritdoc />
    public override Uri ReleaseNotes => Notification.ReleaseNotes;

    /// <summary>
    /// Gets the queue key for a notice.
    /// </summary>
    /// <param name="notice">The notice.</param>
    /// <returns>The key.</returns>
    public static string KeyFor(MinorReleaseNotice notice)
    {
        return "minor:" + notice.Line;
    }

    /// <inheritdoc />
    public override async Task OnShownAsync(CancellationToken cancellationToken)
    {
        if (_isMarked)
        {
            return;
        }

        _isMarked = true;
        OperationResult<MarkMinorReleaseNotifiedResponse> result = await _markNotified.HandleAsync(
            new MarkMinorReleaseNotifiedRequest(Notice.Line),
            cancellationToken);
        if (!result.IsSuccess)
        {
            // Try again the next time it is shown; the next check may announce it again meanwhile.
            _isMarked = false;
            ErrorMessage = $"Could not record that this notice was shown: {result.Error.Message}";
        }
    }

    /// <summary>
    /// Closes the popup.
    /// </summary>
    [RelayCommand]
    private void Acknowledge()
    {
        Close(NotificationOutcome.Dismissed);
    }
}
