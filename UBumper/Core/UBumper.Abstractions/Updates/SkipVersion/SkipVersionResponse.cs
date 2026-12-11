using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.SkipVersion;

/// <summary>
/// The version that was skipped.
/// </summary>
/// <param name="Version">The skipped patch release.</param>
public sealed record SkipVersionResponse(EditorVersion Version);
