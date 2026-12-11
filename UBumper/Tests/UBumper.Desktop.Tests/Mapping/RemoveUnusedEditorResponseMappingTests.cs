using UBumper.Abstractions.Editors.RemoveUnusedEditor;
using UBumper.Desktop.Mapping;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.Mapping;

public sealed class RemoveUnusedEditorResponseMappingTests
{
    [Theory]
    [InlineData(EditorKeptReason.SettingOff, "Kept Unity 6000.3.27f2: removing old editors is turned off in the settings.")]
    [InlineData(EditorKeptReason.IsDefaultEditor, "Kept Unity 6000.3.27f2: it is your default Unity editor.")]
    [InlineData(EditorKeptReason.InUseByRunningEditor, "Kept Unity 6000.3.27f2: a running Unity editor is using it.")]
    [InlineData(EditorKeptReason.NotInstalled, "Unity 6000.3.27f2 is not installed, so there was nothing to remove.")]
    public void MapToSummaryText_SaysWhyTheEditorWasKept_WhenItWasKept(EditorKeptReason reason, string expected)
    {
        // Arrange
        RemoveUnusedEditorResponse response = new(V("6000.3.27f2"), false, reason, [], null);

        // Act
        string text = response.MapToSummaryText();

        // Assert
        Assert.Equal(expected, text);
    }

    [Fact]
    public void MapToSummaryText_ListsThreeProjectsThenACount_WhenManyStillUseIt()
    {
        // Arrange
        RemoveUnusedEditorResponse response = new(V("6000.3.27f2"), false, EditorKeptReason.UsedByProjects, ["A", "B", "C", "D", "E"], null);

        // Act
        string text = response.MapToSummaryText();

        // Assert
        Assert.Equal("Kept Unity 6000.3.27f2: still used by A, B, C, 2 more.", text);
    }

    [Fact]
    public void MapToSummaryText_SaysItWasRemoved_WhenItWasRemoved()
    {
        // Arrange
        RemoveUnusedEditorResponse response = new(V("6000.3.27f2"), true, null, [], null);

        // Act
        string text = response.MapToSummaryText();

        // Assert
        Assert.Equal("Removed Unity 6000.3.27f2.", text);
    }
}
