namespace UBumper.Desktop.ViewModels;

/// <summary>
/// Says how a popup was closed.
/// </summary>
internal sealed class NotificationClosedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationClosedEventArgs"/> class.
    /// </summary>
    /// <param name="outcome">How it was closed.</param>
    public NotificationClosedEventArgs(NotificationOutcome outcome)
    {
        Outcome = outcome;
    }

    /// <summary>
    /// Gets how it was closed.
    /// </summary>
    public NotificationOutcome Outcome { get; }
}
