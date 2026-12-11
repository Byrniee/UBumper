using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.MarkMinorReleaseNotified;

/// <summary>
/// The minor release line recorded as announced.
/// </summary>
/// <param name="Line">The release line.</param>
public sealed record MarkMinorReleaseNotifiedResponse(ReleaseLine Line);
