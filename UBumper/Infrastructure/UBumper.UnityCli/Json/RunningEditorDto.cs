namespace UBumper.UnityCli.Json;

/// <summary>
/// One row of <c>unity editors running</c>.
/// </summary>
internal sealed class RunningEditorDto
{
    /// <summary>
    /// Gets the editor's process id.
    /// </summary>
    public int Pid { get; init; }

    /// <summary>
    /// Gets the open project's folder.
    /// </summary>
    public string? ProjectPath { get; init; }

    /// <summary>
    /// Gets the open project's name.
    /// </summary>
    public string? ProjectName { get; init; }

    /// <summary>
    /// Gets the editor version, or <see langword="null"/> when unknown.
    /// </summary>
    public string? EditorVersion { get; init; }
}
