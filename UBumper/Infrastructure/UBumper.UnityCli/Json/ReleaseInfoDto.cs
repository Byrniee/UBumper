namespace UBumper.UnityCli.Json;

/// <summary>
/// The <c>data</c> of <c>unity editors info &lt;version&gt;</c>. Only the fields U-Bumper uses are read.
/// </summary>
internal sealed class ReleaseInfoDto
{
    /// <summary>
    /// Gets the version.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the changeset.
    /// </summary>
    public string? Changeset { get; init; }

    /// <summary>
    /// Gets the release stream, such as <c>LTS</c>.
    /// </summary>
    public string? Stream { get; init; }

    /// <summary>
    /// Gets the release date, as ISO 8601 text.
    /// </summary>
    public string? ReleaseDate { get; init; }

    /// <summary>
    /// Gets the release notes URL.
    /// </summary>
    public string? ReleaseNotesUrl { get; init; }
}
