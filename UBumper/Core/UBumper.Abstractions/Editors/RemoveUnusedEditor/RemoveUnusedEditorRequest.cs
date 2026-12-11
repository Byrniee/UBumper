using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Editors.RemoveUnusedEditor;

/// <summary>
/// Asks to uninstall an old editor after projects were moved off it, if the settings allow it and nothing needs it.
/// </summary>
/// <param name="Version">The old editor to remove.</param>
/// <param name="Target">The patch release the projects were moved to; it is never removed.</param>
public sealed record RemoveUnusedEditorRequest(EditorVersion Version, EditorVersion Target);
