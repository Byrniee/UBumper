namespace UBumper.Desktop.ViewModels.ReleaseNotes;

/// <summary>
/// What a part of the release notes is.
/// </summary>
internal enum ReleaseNoteBlockKind
{
    /// <summary>A heading, such as <c>Added</c>.</summary>
    Heading = 0,

    /// <summary>An item of a list.</summary>
    Bullet = 1,

    /// <summary>Running text.</summary>
    Paragraph = 2,
}
