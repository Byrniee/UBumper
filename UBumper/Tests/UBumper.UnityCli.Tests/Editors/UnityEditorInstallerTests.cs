using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Editors;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Editors;

public sealed class UnityEditorInstallerTests
{
    private const string EmptySuccess = """{ "success": true, "command": "x", "data": {}, "errors": [], "warnings": [] }""";

    [Fact]
    public async Task InstallLatestPatchAsync_RunsEditorsUpgradeWithoutReplace_WhenCalled()
    {
        // Arrange
        FakeCli cli = new(0, EmptySuccess);
        UnityEditorInstaller installer = new(cli.Client);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["editors", "upgrade", "6000.3.27f2", "--yes"], cli.Arguments);
        Assert.DoesNotContain("--replace", cli.Arguments!);
        Assert.True(cli.Timeout >= TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task UninstallAsync_RunsUninstall_WhenCalled()
    {
        // Arrange
        FakeCli cli = new(0, EmptySuccess);
        UnityEditorInstaller installer = new(cli.Client);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("6000.3.27f2"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["uninstall", "6000.3.27f2", "--yes"], cli.Arguments);
    }

    [Fact]
    public async Task UninstallAsync_ReturnsNotFound_WhenTheEditorIsNotInstalled()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("uninstall-not-installed.json", exitCode: 11);
        UnityEditorInstaller installer = new(cli.Client);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("1999.1.1f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Equal("EDITOR_NOT_INSTALLED", result.Error.Code);
    }
}
