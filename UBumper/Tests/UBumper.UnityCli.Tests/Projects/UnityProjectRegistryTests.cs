using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Projects;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Projects;

public sealed class UnityProjectRegistryTests
{
    [Fact]
    public async Task GetProjectsAsync_MapsEveryProject_WhenTheRegistryListsThem()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("projects.json");
        UnityProjectRegistry registry = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<UnityProject>> result = await registry.GetProjectsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["projects", "--all", "--long"], cli.Arguments);
        Assert.Equal(4, result.Value.Count);

        UnityProject racer = result.Value[1];
        Assert.Equal("SampleRacer", racer.Title);
        Assert.Equal(@"C:\Users\dev\projects\SampleRacer", racer.Path);
        Assert.Equal(EditorVersion.Parse("6000.3.27f2"), racer.Version);
        Assert.Equal("22188f149405", racer.Changeset);
        Assert.Equal("x86_64", racer.Architecture);
        Assert.True(racer.IsFavorite);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1796900001000), racer.LastModified);
    }

    [Fact]
    public async Task GetProjectsAsync_MapsAnEmptyChangesetToNull_WhenTheRegistryHasNone()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("projects.json");
        UnityProjectRegistry registry = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<UnityProject>> result = await registry.GetProjectsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        UnityProject legacy = Assert.Single(result.Value, project => project.Title == "SampleLegacy");
        Assert.Null(legacy.Changeset);
        Assert.Equal(EditorVersion.Parse("2021.3.27f1"), legacy.Version);
    }

    [Fact]
    public async Task GetProjectsAsync_SkipsProjects_WhenTheirVersionOrPathCannotBeRead()
    {
        // Arrange
        const string envelope = """
            { "success": true, "command": "projects list", "errors": [], "warnings": [], "data": { "items": [
              { "title": "Good", "path": "C:\\dev\\Good", "version": "2022.3.62f3", "architecture": "x86_64", "changeset": "", "isFavorite": false },
              { "title": "BadVersion", "path": "C:\\dev\\Bad", "version": "", "architecture": "x86_64" },
              { "title": "NoPath", "version": "2022.3.62f3" }
            ], "total": 3, "nextPage": null, "partial": false } }
            """;
        FakeCli cli = new(0, envelope);
        UnityProjectRegistry registry = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<UnityProject>> result = await registry.GetProjectsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        UnityProject project = Assert.Single(result.Value);
        Assert.Equal("Good", project.Title);
        Assert.Null(project.LastModified);
    }

    [Fact]
    public async Task GetRunningEditorsAsync_MapsTheRunningEditor_WhenOneIsOpen()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-running.json");
        UnityProjectRegistry registry = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<RunningEditor>> result = await registry.GetRunningEditorsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["editors", "running"], cli.Arguments);
        RunningEditor editor = Assert.Single(result.Value);
        Assert.Equal(12345, editor.ProcessId);
        Assert.Equal(@"C:\Users\dev\projects\SampleGame", editor.ProjectPath);
        Assert.Equal(EditorVersion.Parse("6000.3.27f2"), editor.EditorVersion);
    }

    [Fact]
    public async Task GetRunningEditorsAsync_ReturnsAnEmptyList_WhenNoEditorIsOpen()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-running-empty.json");
        UnityProjectRegistry registry = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<RunningEditor>> result = await registry.GetRunningEditorsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }
}
