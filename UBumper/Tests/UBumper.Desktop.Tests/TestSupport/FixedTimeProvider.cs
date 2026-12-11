namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// A <see cref="TimeProvider"/> fixed at one moment, in UTC.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
