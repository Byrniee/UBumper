using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.UnskipVersion;

/// <summary>
/// Asks to offer a skipped patch release again. A check is started so it can come back at once.
/// </summary>
/// <param name="Version">The skipped version.</param>
public sealed record UnskipVersionRequest(EditorVersion Version);
