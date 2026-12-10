using UBumper.Domain.Versions;

namespace UBumper.Domain.Releases;

/// <summary>
/// Details of one Unity editor release.
/// </summary>
/// <param name="Version">The editor version.</param>
/// <param name="Changeset">The changeset (revision hash), such as <c>22188f149405</c>, written into <c>ProjectVersion.txt</c>.</param>
/// <param name="Stream">Unity's name for the release stream, such as <c>LTS</c>, <c>SUPPORTED</c> or <c>BETA</c>.</param>
/// <param name="ReleaseDate">When the release was published, when known.</param>
/// <param name="ReleaseNotesUrl">Where the release notes are, when known.</param>
public sealed record ReleaseInfo(
    EditorVersion Version,
    string Changeset,
    string Stream,
    DateTimeOffset? ReleaseDate,
    Uri? ReleaseNotesUrl);
