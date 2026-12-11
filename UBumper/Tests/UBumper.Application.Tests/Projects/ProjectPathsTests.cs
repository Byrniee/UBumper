using UBumper.Application.Projects;

namespace UBumper.Application.Tests.Projects;

public sealed class ProjectPathsTests
{
    [Fact]
    public void Normalize_IgnoresSeparatorStyleAndATrailingSeparator_WhenComparing()
    {
        // Arrange
        string registry = "C:/Projects/Game";
        string running = "C:/Projects/Game/";

        // Act
        bool same = ProjectPaths.Comparer.Equals(ProjectPaths.Normalize(registry), ProjectPaths.Normalize(running));

        // Assert
        Assert.True(same);
    }

    [Fact]
    public void ToSet_LeavesOutMissingPaths_WhenSomeAreNull()
    {
        // Arrange
        string?[] paths = ["C:/Projects/A", null];

        // Act
        HashSet<string> set = ProjectPaths.ToSet(paths);

        // Assert
        Assert.Single(set);
    }
}
