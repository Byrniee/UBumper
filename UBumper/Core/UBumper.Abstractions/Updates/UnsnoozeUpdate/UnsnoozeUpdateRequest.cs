using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.UnsnoozeUpdate;

/// <summary>
/// Asks to end a patch release's snooze now. A check is started so it can come back at once.
/// </summary>
/// <param name="Version">The snoozed version.</param>
public sealed record UnsnoozeUpdateRequest(EditorVersion Version);
