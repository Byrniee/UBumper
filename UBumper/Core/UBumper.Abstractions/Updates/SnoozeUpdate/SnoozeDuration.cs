namespace UBumper.Abstractions.Updates.SnoozeUpdate;

/// <summary>
/// How long to snooze an update notification.
/// </summary>
public enum SnoozeDuration
{
    /// <summary>
    /// One hour from now.
    /// </summary>
    OneHour = 0,

    /// <summary>
    /// Until 20:00 local time today, or one hour from now when that has already passed.
    /// </summary>
    Tonight = 1,

    /// <summary>
    /// Until 09:00 local time tomorrow.
    /// </summary>
    Tomorrow = 2,
}
