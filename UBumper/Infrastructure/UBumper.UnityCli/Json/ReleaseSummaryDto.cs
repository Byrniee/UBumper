namespace UBumper.UnityCli.Json;

/// <summary>
/// One row of <c>unity releases</c>.
/// </summary>
internal sealed class ReleaseSummaryDto
{
    /// <summary>
    /// Gets the version.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the architecture.
    /// </summary>
    public string? Architecture { get; init; }

    /// <summary>
    /// Gets the release stream, such as <c>LTS</c> or <c>ALPHA</c>.
    /// </summary>
    public string? Stream { get; init; }

    /// <summary>
    /// Gets a value indicating whether this is an LTS release.
    /// </summary>
    public bool Lts { get; init; }

    /// <summary>
    /// Gets a value indicating whether it is installed.
    /// </summary>
    public bool Installed { get; init; }
}
