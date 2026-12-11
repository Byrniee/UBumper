using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Handlers;
using UBumper.Abstractions.Platform;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Notifications;
using UBumper.Desktop.Services;
using UBumper.Domain.Results;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The popup for a new patch release: Update, Remind me later, Skip this version and Release notes.
/// </summary>
internal sealed partial class PatchNotificationViewModel : NotificationViewModel
{
    private readonly IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> _snooze;
    private readonly IRequestHandler<SkipVersionRequest, SkipVersionResponse> _skip;
    private readonly IUpdateFlowLauncher _updateFlow;

    /// <summary>
    /// Initializes a new instance of the <see cref="PatchNotificationViewModel"/> class.
    /// </summary>
    /// <param name="update">The update to show.</param>
    /// <param name="snooze">Snoozes the update.</param>
    /// <param name="skip">Skips the version.</param>
    /// <param name="updateFlow">Starts the install flow.</param>
    /// <param name="urlLauncher">Opens the release notes.</param>
    public PatchNotificationViewModel(
        PatchUpdate update,
        IRequestHandler<SnoozeUpdateRequest, SnoozeUpdateResponse> snooze,
        IRequestHandler<SkipVersionRequest, SkipVersionResponse> skip,
        IUpdateFlowLauncher updateFlow,
        IUrlLauncher urlLauncher)
        : base(urlLauncher)
    {
        Update = update;
        Notification = update.MapToPatchNotification();
        _snooze = snooze;
        _skip = skip;
        _updateFlow = updateFlow;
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
    /// Starts the install flow and closes the popup.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the flow has started.</returns>
    [RelayCommand]
    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        await _updateFlow.LaunchAsync(Update, cancellationToken);
        Close(NotificationOutcome.Dismissed);
    }

    /// <summary>
    /// Snoozes the update and closes the popup.
    /// </summary>
    /// <param name="duration">How long to snooze it.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the snooze is saved.</returns>
    [RelayCommand]
    private async Task SnoozeAsync(SnoozeDuration duration, CancellationToken cancellationToken)
    {
        OperationResult<SnoozeUpdateResponse> result = await RunAsync(
            () => _snooze.HandleAsync(new SnoozeUpdateRequest(Update.Target, duration), cancellationToken));
        Finish(result.IsSuccess ? null : result.Error, "snooze");
    }

    /// <summary>
    /// Skips the version and closes the popup.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the skip is saved.</returns>
    [RelayCommand]
    private async Task SkipAsync(CancellationToken cancellationToken)
    {
        OperationResult<SkipVersionResponse> result = await RunAsync(
            () => _skip.HandleAsync(new SkipVersionRequest(Update.Target), cancellationToken));
        Finish(result.IsSuccess ? null : result.Error, "skip");
    }

    private async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            return await action();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Finish(OperationError? error, string action)
    {
        if (error is null)
        {
            Close(NotificationOutcome.Resolved);
            return;
        }

        ErrorMessage = $"Could not {action} {Update.Target}: {error.Message}";
    }
}
