namespace UBumper.Abstractions.Updates.Monitoring;

/// <summary>
/// Tells the background update checks that the settings they run on have changed.
/// </summary>
public interface IUpdateScheduleNotifier
{
    /// <summary>
    /// The poll interval was changed: the next check is worked out again from the last one, without waiting for
    /// the old interval to run out.
    /// </summary>
    void PollIntervalChanged();
}
