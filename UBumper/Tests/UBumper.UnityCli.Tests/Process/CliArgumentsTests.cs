using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Tests.Process;

public sealed class CliArgumentsTests
{
    [Fact]
    public void Build_AppendsGlobalFlags_WhenThereIsNoSeparator()
    {
        // Arrange
        string[] command = ["editors", "info", "6000.3.27f2"];

        // Act
        IReadOnlyList<string> arguments = CliArguments.Build(command);

        // Assert
        Assert.Equal(
            ["editors", "info", "6000.3.27f2", "--json", "--no-banner", "--non-interactive", "--no-color", "--no-pager"],
            arguments);
    }

    [Fact]
    public void Build_PutsGlobalFlagsBeforeTheSeparator_WhenEditorArgumentsFollow()
    {
        // Arrange
        string[] command = ["run", "C:/p", "--", "-nographics"];

        // Act
        IReadOnlyList<string> arguments = CliArguments.Build(command);

        // Assert
        Assert.Equal(
            ["run", "C:/p", "--json", "--no-banner", "--non-interactive", "--no-color", "--no-pager", "--", "-nographics"],
            arguments);
    }

    [Fact]
    public void Build_KeepsArgumentsWithSpacesWhole_WhenAPathHasSpaces()
    {
        // Arrange
        string[] command = ["run", @"C:\Users\dev\My Game"];

        // Act
        IReadOnlyList<string> arguments = CliArguments.Build(command);

        // Assert
        Assert.Equal(@"C:\Users\dev\My Game", arguments[1]);
    }

    [Fact]
    public void Build_ReturnsOnlyGlobalFlags_WhenTheCommandIsEmpty()
    {
        // Act
        IReadOnlyList<string> arguments = CliArguments.Build([]);

        // Assert
        Assert.Equal(CliArguments.GlobalFlags, arguments);
    }

    [Fact]
    public void Build_UsesNdjsonInsteadOfJson_WhenGivenTheStreamingFlags()
    {
        // Arrange
        string[] command = ["editors", "upgrade", "6000.3.27f2", "--yes"];

        // Act
        IReadOnlyList<string> arguments = CliArguments.Build(command, CliArguments.StreamingFlags);

        // Assert
        Assert.Equal(
            ["editors", "upgrade", "6000.3.27f2", "--yes", "--format", "ndjson", "--no-banner", "--non-interactive", "--no-color", "--no-pager"],
            arguments);
        Assert.DoesNotContain("--json", arguments);
    }
}
