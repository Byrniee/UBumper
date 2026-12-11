using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Editors.RemoveUnusedEditor;

/// <summary>
/// Whether an old editor was removed, and if not, why.
/// </summary>
/// <param name="Version">The old editor.</param>
/// <param name="Removed">Whether it was uninstalled.</param>
/// <param name="KeptReason">Why it was kept, or <see langword="null"/> when it was removed.</param>
/// <param name="UsedBy">The titles of the projects that still use it, when <paramref name="KeptReason"/> is <see cref="EditorKeptReason.UsedByProjects"/>.</param>
/// <param name="Detail">More detail for <see cref="EditorKeptReason.CouldNotCheck"/> and <see cref="EditorKeptReason.UninstallFailed"/>.</param>
public sealed record RemoveUnusedEditorResponse(
    EditorVersion Version,
    bool Removed,
    EditorKeptReason? KeptReason,
    IReadOnlyList<string> UsedBy,
    string? Detail);
