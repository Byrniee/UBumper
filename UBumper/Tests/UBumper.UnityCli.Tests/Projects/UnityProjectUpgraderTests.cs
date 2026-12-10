using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Projects;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Projects;

public sealed class UnityProjectUpgraderTests
{
    [Fact]
    public async Task UpgradeAsync_RunsTheProjectInBatchModeWithTheTargetEditor_WhenCalled()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("run-success.json");
        UnityProjectUpgrader upgrader = new(cli.Client);

        // Act
        OperationResult result = await upgrader.UpgradeAsync(@"C:\Users\dev\projects\SampleGame", EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(cli.Arguments);
        Assert.Equal(["run", @"C:\Users\dev\projects\SampleGame", "--editor-version", "6000.7.0f1", "--timeout"], cli.Arguments.Take(5));
        Assert.Equal("--no-tail", cli.Arguments[^1]);
        Assert.DoesNotContain("-quit", cli.Arguments);
        Assert.DoesNotContain("--wait", cli.Arguments);
    }

    [Fact]
    public async Task UpgradeAsync_StopsTheEditorBeforeTheRunnerTimesOut_WhenCalled()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("run-success.json");
        UnityProjectUpgrader upgrader = new(cli.Client);

        // Act
        await upgrader.UpgradeAsync(@"C:\dev\Game", EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        int editorTimeoutSeconds = int.Parse(cli.Arguments![5], System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(TimeSpan.FromSeconds(editorTimeoutSeconds) < cli.Timeout);
    }

    [Fact]
    public async Task UpgradeAsync_ReturnsNotFound_WhenThePathIsNotAProject()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("projects-upgrade-not-a-project.json", exitCode: 11);
        UnityProjectUpgrader upgrader = new(cli.Client);

        // Act
        OperationResult result = await upgrader.UpgradeAsync(@"C:\nonexistent\proj", EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Equal("NOT_A_PROJECT", result.Error.Code);
    }
}
