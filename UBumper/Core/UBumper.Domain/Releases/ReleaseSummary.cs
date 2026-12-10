using UBumper.Domain.Versions;

namespace UBumper.Domain.Releases;

/// <summary>
/// One entry in the list of Unity releases available for download.
/// </summary>
/// <param name="Version">The editor version.</param>
/// <param name="Architecture">The CPU architecture of the build.</param>
/// <param name="Stream">Unity's name for the release stream, such as <c>LTS</c>, <c>SUPPORTED</c> or <c>ALPHA</c>.</param>
/// <param name="IsLts">Whether the release is a long-term-support release.</param>
/// <param name="IsInstalled">Whether the release is installed on this machine.</param>
public sealed record ReleaseSummary(EditorVersion Version, string Architecture, string Stream, bool IsLts, bool IsInstalled);
