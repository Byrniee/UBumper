using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.SnoozeUpdate;

/// <summary>
/// The snooze that was recorded.
/// </summary>
/// <param name="Target">The snoozed patch release.</param>
/// <param name="Until">When the snooze ends.</param>
public sealed record SnoozeUpdateResponse(EditorVersion Target, DateTimeOffset Until);
