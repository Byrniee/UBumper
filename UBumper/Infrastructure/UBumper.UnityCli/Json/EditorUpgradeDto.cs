namespace UBumper.UnityCli.Json;

/// <summary>
/// One row of <c>unity editors upgrade --all --dry-run</c>.
/// </summary>
internal sealed class EditorUpgradeDto
{
    /// <summary>
    /// Gets the installed version.
    /// </summary>
    public string? Current { get; init; }

    /// <summary>
    /// Gets the editor architecture.
    /// </summary>
    public string? Architecture { get; init; }

    /// <summary>
    /// Gets the newest patch in the line, or <see langword="null"/> when there is none.
    /// </summary>
    public string? Target { get; init; }

    /// <summary>
    /// Gets a value indicating whether a newer patch exists.
    /// </summary>
    public bool UpgradeAvailable { get; init; }
}
