namespace UBumper.Application.Tests.TestSupport;

/// <summary>
/// A <see cref="TimeProvider"/> with a fixed current time and local time zone.
/// </summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    public FakeTimeProvider(DateTimeOffset utcNow, TimeZoneInfo? localTimeZone = null)
    {
        UtcNow = utcNow;
        Zone = localTimeZone ?? TimeZoneInfo.Utc;
    }

    public DateTimeOffset UtcNow { get; set; }

    public TimeZoneInfo Zone { get; set; }

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override DateTimeOffset GetUtcNow()
    {
        return UtcNow;
    }
}
