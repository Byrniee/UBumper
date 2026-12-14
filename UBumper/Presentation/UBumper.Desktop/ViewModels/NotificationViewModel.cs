using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UBumper.Abstractions.Platform;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// One popup: a patch update or a minor-release notice.
/// </summary>
internal abstract partial class NotificationViewModel : ObservableObject
{
    private readonly IUrlLauncher _urlLauncher;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationViewModel"/> class.
    /// </summary>
    /// <param name="urlLauncher">Opens the release notes.</param>
    protected NotificationViewModel(IUrlLauncher urlLauncher)
    {
        _urlLauncher = urlLauncher;
    }

    /// <summary>
    /// Raised when the popup should close.
    /// </summary>
    public event EventHandler<NotificationClosedEventArgs>? Closed;

    /// <summary>
    /// Gets the key that identifies the popup; a second popup with the same key replaces it in the queue.
    /// </summary>
    public abstract string Key { get; }

    /// <summary>
    /// Gets the popup's heading.
    /// </summary>
    public abstract string Title { get; }

    /// <summary>
    /// Gets the tray menu item that reopens the popup.
    /// </summary>
    public abstract string MenuHeader { get; }

    /// <summary>
    /// Gets the release notes page.
    /// </summary>
    public abstract Uri ReleaseNotes { get; }

    /// <summary>
    /// Gets what the close button says it does.
    /// </summary>
    public virtual string DismissToolTip => "Hide until the next check";

    /// <summary>
    /// Gets or sets the message shown when an action failed.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an action is running.
    /// </summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Called once the popup is on screen.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the work is done.</returns>
    public virtual Task OnShownAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Closes the popup.
    /// </summary>
    /// <param name="outcome">How it was closed.</param>
    protected void Close(NotificationOutcome outcome)
    {
        Closed?.Invoke(this, new NotificationClosedEventArgs(outcome));
    }

    /// <summary>
    /// Hides the popup until the next check (the ✕ button).
    /// </summary>
    [RelayCommand]
    private void Dismiss()
    {
        Close(NotificationOutcome.Dismissed);
    }

    /// <summary>
    /// Opens the release notes in the default browser.
    /// </summary>
    [RelayCommand]
    private void OpenReleaseNotes()
    {
        if (!_urlLauncher.Open(ReleaseNotes))
        {
            ErrorMessage = $"Could not open {ReleaseNotes} in your browser.";
        }
    }
}
