using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Notifications;
using UBumper.Desktop.Services;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The popup for a new patch release: Open (the main window at this update) and Remind me later (tomorrow).
/// </summary>
internal sealed partial class PatchNotificationViewModel : NotificationViewModel
{
    private readonly IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> _snooze;
    private readonly IMainWindowLauncher _mainWindow;

    /// <summary>
    /// Initializes a new instance of the <see cref="PatchNotificationViewModel"/> class.
    /// </summary>
    /// <param name="update">The update to show.</param>
    /// <param name="snooze">Snoozes the update.</param>
    /// <param name="mainWindow">Opens the main window.</param>
    /// <param name="urlLauncher">Opens the release notes.</param>
    public PatchNotificationViewModel(
        PatchUpdate update,
        IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> snooze,
        IMainWindowLauncher mainWindow,
        IUrlLauncher urlLauncher)
        : base(urlLauncher)
    {
        Update = update;
        Notification = update.MapToPatchNotification();
        _snooze = snooze;
        _mainWindow = mainWindow;
    }

    /// <summary>
    /// Gets the update shown.
    /// </summary>
    public PatchUpdate Update { get; }

    /// <summary>
    /// Gets the popup text.
    /// </summary>
    public PatchNotification Notification { get; }

    /// <inheritdoc />
    public override string Key => KeyFor(Update);

    /// <inheritdoc />
    public override string Title => Notification.Title;

    /// <inheritdoc />
    public override string MenuHeader => Notification.MenuHeader;

    /// <inheritdoc />
    public override Uri ReleaseNotes => Notification.ReleaseNotes;

    /// <summary>
    /// Gets the queue key for an update.
    /// </summary>
    /// <param name="update">The update.</param>
    /// <returns>The key.</returns>
    public static string KeyFor(PatchUpdate update)
    {
        return "patch:" + update.Target;
    }

    /// <summary>
    /// Opens the main window at this update and closes the popup.
    /// </summary>
    [RelayCommand]
    private void Open()
    {
        _mainWindow.Show(Update.Target);
        Close(NotificationOutcome.Dismissed);
    }

    /// <summary>
    /// Hides the update until tomorrow morning.
    /// </summary>
    /// <param name="cancellationToken">Stops the save.</param>
    /// <returns>A task that completes when the snooze is saved.</returns>
    [RelayCommand]
    private async Task RemindLaterAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;
        OperationResult<SnoozeUpdateResponse> result;
        try
        {
            result = await _snooze.HandleAsync(new SnoozeUpdateRequest(Update.Target, SnoozeDuration.Tomorrow), cancellationToken);
        }
        finally
        {
            IsBusy = false;
        }

        if (result.IsSuccess)
        {
            Close(NotificationOutcome.Resolved);
            return;
        }

        ErrorMessage = $"Could not snooze {Update.Target}: {result.Error.Message}";
    }
}
