using Microsoft.Extensions.Logging.Abstractions;
using UBumper.Domain.Editors;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Editors;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Editors;

public sealed class UnityEditorInstallerTests
{
    private const string EmptySuccess = """{ "success": true, "command": "x", "data": {}, "errors": [], "warnings": [] }""";
    private const string ResultSuccess = """{"type":"result","success":true,"command":"editors upgrade","data":{},"errors":[],"warnings":[]}""";

    [Fact]
    public async Task InstallLatestPatchAsync_StreamsEditorsUpgradeWithoutReplaceOrEula_WhenLicencesAreNotAccepted()
    {
        // Arrange
        FakeCli cli = new(0, ResultSuccess);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(cli.IsStreaming);
        Assert.Equal(["editors", "upgrade", "6000.3.27f2", "--yes"], cli.Arguments);
        Assert.DoesNotContain("--replace", cli.Arguments!);
        Assert.True(cli.Timeout >= TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task InstallLatestPatchAsync_PassesAcceptEula_WhenTheUserAcceptedTheLicences()
    {
        // Arrange
        FakeCli cli = new(0, ResultSuccess);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), true, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["editors", "upgrade", "6000.3.27f2", "--yes", "--accept-eula"], cli.Arguments);
    }

    [Fact]
    public async Task InstallAsync_StreamsInstallOfTheVersion_WhenCalled()
    {
        // Arrange
        FakeCli cli = new(0, ResultSuccess);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallAsync(EditorVersion.Parse("6000.3.30f1"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["install", "6000.3.30f1", "--yes"], cli.Arguments);
    }

    [Fact]
    public async Task InstallLatestPatchAsync_ReportsDownloadThenInstallProgress_WhenReplayingTheRecordedInstall()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-upgrade-ndjson.ndjson");
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);
        RecordingProgress progress = new();

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, progress, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        List<InstallProgress> reports = progress.Reports;
        Assert.Equal(new InstallProgress(InstallPhase.Downloading, 0, "Starting install..."), reports[0]);
        int firstInstall = reports.FindIndex(report => report.Phase == InstallPhase.Installing);
        Assert.True(firstInstall > 0);
        Assert.All(reports.Take(firstInstall), report => Assert.Equal(InstallPhase.Downloading, report.Phase));
        Assert.All(reports.Skip(firstInstall), report => Assert.Equal(InstallPhase.Installing, report.Phase));
        Assert.Equal(
            ["Installing 6000.3.30f1-x86_64...", "Installing Web Build Support...", "Installing Windows Build Support (IL2CPP)..."],
            reports.Skip(firstInstall).Where(report => report.Percent is null).Select(report => report.Message));
        Assert.Equal(new InstallProgress(InstallPhase.Installing, 100, "Install complete"), reports[^1]);
        Assert.Equal(100, reports.Take(firstInstall).Max(report => report.Percent));
    }

    [Fact]
    public async Task InstallLatestPatchAsync_ReturnsLicenceAcceptanceRequired_WhenTheResultFrameNamesAnEula()
    {
        // Arrange (not recorded: the shape of the CLI's EULA refusal is assumed from its message key)
        const string Refusal = """{"type":"result","success":false,"command":"editors upgrade","data":null,"errors":[{"code":"INSTALL_EULA_REQUIRED","message":"Android SDK & NDK Tools has a licence. Re-run with --accept-eula to accept it."}],"warnings":[]}""";
        FakeCli cli = new(2, Refusal);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.LicenceAcceptanceRequired, result.Error.Kind);
        Assert.Contains("--accept-eula", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InstallLatestPatchAsync_ReturnsBusy_WhenTheInstallLockIsHeld()
    {
        // Arrange
        const string Busy = """{"type":"result","success":false,"command":"editors upgrade","data":null,"errors":[{"code":"INSTALL_LOCK_BUSY","message":"Another install is in progress."}],"warnings":[]}""";
        FakeCli cli = new(9, Busy);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Busy, result.Error.Kind);
    }

    [Fact]
    public async Task InstallLatestPatchAsync_ReturnsInvalidOutput_WhenNoResultFrameArrives()
    {
        // Arrange
        FakeCli cli = new(0, """{"type":"progress","pct":10,"msg":"Downloading","phase":"download"}""");
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
    }

    [Fact]
    public async Task InstallLatestPatchAsync_ReturnsTheExitCodesKind_WhenTheCliDiesWithoutAResult()
    {
        // Arrange
        FakeCli cli = new(6, string.Empty, "installer crashed");
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.InstallLatestPatchAsync(EditorVersion.Parse("6000.3.27f2"), false, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Contains("installer crashed", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UninstallAsync_RunsUninstall_WhenCalled()
    {
        // Arrange
        FakeCli cli = new(0, EmptySuccess);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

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
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("1999.1.1f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Equal("EDITOR_NOT_INSTALLED", result.Error.Code);
        Assert.Null(cli.ElevatedArguments);
    }

    [Fact]
    public async Task UninstallAsync_RetriesAsAdministrator_WhenTheCliNeedsElevation()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("uninstall-elevation-needs-terminal.json", exitCode: 2);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["uninstall", "6000.7.0f1", "--yes"], cli.ElevatedArguments);
    }

    [Fact]
    public async Task UninstallAsync_ReturnsElevationRequired_WhenTheAdministratorPromptIsDeclined()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("uninstall-elevation-needs-terminal.json", exitCode: 2);
        cli.ElevatedResult = OperationResult<int>.Failure(ErrorKind.Cancelled, "The administrator prompt was declined.");
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.ElevationRequired, result.Error.Kind);
        Assert.Contains("declined", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UninstallAsync_PointsAtTheTerminal_WhenThisSystemCannotElevate()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("uninstall-elevation-needs-terminal.json", exitCode: 2);
        cli.ElevatedResult = OperationResult<int>.Failure(ErrorKind.ElevationRequired, "Only Windows can elevate.");
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.ElevationRequired, result.Error.Kind);
        Assert.Contains("unity uninstall 6000.7.0f1", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UninstallAsync_ReturnsTheExitCode_WhenTheElevatedRunFails()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("uninstall-elevation-needs-terminal.json", exitCode: 2);
        cli.ElevatedResult = OperationResult<int>.Success(6);
        UnityEditorInstaller installer = new(cli.Client, NullLogger<UnityEditorInstaller>.Instance);

        // Act
        OperationResult result = await installer.UninstallAsync(EditorVersion.Parse("6000.7.0f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Contains("exit code 6", result.Error.Message, StringComparison.Ordinal);
    }
}
