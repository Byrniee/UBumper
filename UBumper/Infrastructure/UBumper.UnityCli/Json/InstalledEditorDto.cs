namespace UBumper.UnityCli.Json;

/// <summary>
/// One row of <c>unity editors --installed</c>.
/// </summary>
internal sealed class InstalledEditorDto
{
    /// <summary>
    /// Gets the editor version.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets the editor architecture.
    /// </summary>
    public string? Architecture { get; init; }

    /// <summary>
    /// Gets the path of the editor executable.
    /// </summary>
    public string? Location { get; init; }

    /// <summary>
    /// Gets the installed platform modules.
    /// </summary>
    public IReadOnlyList<string>? ModuleNames { get; init; }

    /// <summary>
    /// Gets a value indicating whether this is the CLI's default editor.
    /// </summary>
    public bool Default { get; init; }
}
