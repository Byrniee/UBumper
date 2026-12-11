namespace UBumper.Desktop.ViewModels;

/// <summary>
/// How a popup was closed.
/// </summary>
internal enum NotificationOutcome
{
    /// <summary>
    /// Closed without a decision (✕, OK or Update); it comes back after the next check if still relevant.
    /// </summary>
    Dismissed = 0,

    /// <summary>
    /// The user snoozed or skipped the update, so it is no longer pending.
    /// </summary>
    Resolved = 1,
}
