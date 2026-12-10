using UBumper.Domain.Versions;

namespace UBumper.Domain.Editors;

/// <summary>
/// Whether a newer patch exists, in the same release line, for an installed editor.
/// </summary>
/// <param name="Current">The installed editor version.</param>
/// <param name="Architecture">The CPU architecture of the installed editor.</param>
/// <param name="Target">The newest patch in the same release line, or <see langword="null"/> when the installed editor is already the newest.</param>
public sealed record PatchUpgrade(EditorVersion Current, string Architecture, EditorVersion? Target)
{
    /// <summary>
    /// Gets a value indicating whether a newer patch is available.
    /// </summary>
    public bool IsAvailable => Target is not null && Target > Current;
}
