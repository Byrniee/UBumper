using UBumper.Desktop.Mapping;
using UBumper.Desktop.ViewModels.ReleaseNotes;

namespace UBumper.Desktop.Tests.Mapping;

public sealed class ReleaseNotesMappingTests
{
    [Fact]
    public void MapToReleaseNoteBlocks_ReadsHeadingsAndWrappedItems_WhenTheNotesAreAChangelogSection()
    {
        // Arrange
        string notes = "\r\n### Added\r\n\r\n- **Remind me later** can hide\r\n  an update ([#1](https://example.com/1)).\r\n  - A `nested` item.\r\n\r\nThanks.\r\n\r\n[1.1.0]: https://example.com\r\n";

        // Act
        IReadOnlyList<ReleaseNoteBlock> blocks = notes.MapToReleaseNoteBlocks();

        // Assert
        Assert.Equal(
            [
                new ReleaseNoteBlock(ReleaseNoteBlockKind.Heading, "Added"),
                new ReleaseNoteBlock(ReleaseNoteBlockKind.Bullet, "Remind me later can hide an update (#1)."),
                new ReleaseNoteBlock(ReleaseNoteBlockKind.Bullet, "A nested item.", true),
                new ReleaseNoteBlock(ReleaseNoteBlockKind.Paragraph, "Thanks."),
            ],
            blocks);
    }

    [Fact]
    public void MapToReleaseNoteBlocks_ReturnsNothing_WhenThereAreNoNotes()
    {
        // Act and Assert
        Assert.Empty(string.Empty.MapToReleaseNoteBlocks());
    }
}
