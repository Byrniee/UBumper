using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.SkipVersion;

/// <summary>
/// Asks never to offer a patch release again. A newer patch in the same line is still offered.
/// </summary>
/// <param name="Version">The patch release to skip.</param>
public sealed record SkipVersionRequest(EditorVersion Version);
