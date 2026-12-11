using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.SnoozeUpdate;

/// <summary>
/// Asks to hide the notification for a patch release for a while.
/// </summary>
/// <param name="Target">The patch release to snooze.</param>
/// <param name="Duration">How long to snooze it.</param>
public sealed record SnoozeUpdateRequest(EditorVersion Target, SnoozeDuration Duration);
