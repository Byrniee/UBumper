using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.MarkMinorReleaseNotified;

/// <summary>
/// Records that the user has been shown the notice for a minor release, so it is not announced again.
/// </summary>
/// <param name="Line">The minor release line that was announced, such as <c>6000.8</c>.</param>
public sealed record MarkMinorReleaseNotifiedRequest(ReleaseLine Line);
