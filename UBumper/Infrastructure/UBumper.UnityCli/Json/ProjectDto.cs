namespace UBumper.UnityCli.Json;

/// <summary>
/// One row of <c>unity projects --all --long</c>. Only the fields U-Bumper uses are read.
/// </summary>
internal sealed class ProjectDto
{
    /// <summary>
    /// Gets the display name.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets the project folder.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    /// Gets the editor version the project uses.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the editor architecture.
    /// </summary>
    public string? Architecture { get; init; }

    /// <summary>
    /// Gets the editor changeset; empty when unknown.
    /// </summary>
    public string? Changeset { get; init; }

    /// <summary>
    /// Gets when the project was last modified, in Unix milliseconds.
    /// </summary>
    public long? LastModified { get; init; }

    /// <summary>
    /// Gets a value indicating whether the project is a Hub favourite.
    /// </summary>
    public bool IsFavorite { get; init; }
}
