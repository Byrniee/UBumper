using Avalonia;
using Avalonia.Media;

namespace UBumper.Desktop.ViewModels.ReleaseNotes;

/// <summary>
/// One heading, list item or paragraph of the release notes, as plain text.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Text">Its text.</param>
/// <param name="IsNested">Whether it is a list item inside another one.</param>
internal sealed record ReleaseNoteBlock(ReleaseNoteBlockKind Kind, string Text, bool IsNested = false)
{
    /// <summary>
    /// Gets a value indicating whether it is a heading.
    /// </summary>
    public bool IsHeading => Kind == ReleaseNoteBlockKind.Heading;

    /// <summary>
    /// Gets a value indicating whether it is a list item.
    /// </summary>
    public bool IsBullet => Kind == ReleaseNoteBlockKind.Bullet;

    /// <summary>
    /// Gets how heavy its text is.
    /// </summary>
    public FontWeight Weight => IsHeading ? FontWeight.SemiBold : FontWeight.Normal;

    /// <summary>
    /// Gets the space around it.
    /// </summary>
    public Thickness Margin => IsHeading ? new Thickness(0, 8, 0, 0) : new Thickness(IsNested ? 18 : 0, 0, 0, 0);
}
