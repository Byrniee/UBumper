using UBumper.Domain.Editors;
using UBumper.Domain.Releases;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Mapping;

namespace UBumper.UnityCli.Tests.Mapping;

public sealed class MappingTests
{
    [Fact]
    public void MapToPatchUpgrade_ReturnsNoTarget_WhenTheTargetIsUnreadable()
    {
        // Arrange
        EditorUpgradeDto dto = new() { Current = "2022.3.21f1", Architecture = "x86_64", Target = "garbage", UpgradeAvailable = true };

        // Act
        PatchUpgrade? upgrade = dto.MapToPatchUpgrade();

        // Assert
        Assert.NotNull(upgrade);
        Assert.Null(upgrade.Target);
        Assert.False(upgrade.IsAvailable);
    }

    [Fact]
    public void MapToPatchUpgrade_ReturnsNull_WhenTheCurrentVersionIsUnreadable()
    {
        // Arrange
        EditorUpgradeDto dto = new() { Current = null, Target = "2022.3.62f3", UpgradeAvailable = true };

        // Act
        PatchUpgrade? upgrade = dto.MapToPatchUpgrade();

        // Assert
        Assert.Null(upgrade);
    }

    [Fact]
    public void MapToInstalledEditor_ReturnsNull_WhenTheVersionIsUnreadable()
    {
        // Arrange
        InstalledEditorDto dto = new() { Version = "6000.3", Location = "x" };

        // Act
        InstalledEditor? editor = dto.MapToInstalledEditor();

        // Assert
        Assert.Null(editor);
    }

    [Fact]
    public void MapToReleaseInfo_ReturnsNull_WhenTheChangesetIsMissing()
    {
        // Arrange
        ReleaseInfoDto dto = new() { Version = "6000.3.30f1", Changeset = " " };

        // Act
        ReleaseInfo? info = dto.MapToReleaseInfo();

        // Assert
        Assert.Null(info);
    }

    [Fact]
    public void MapToReleaseInfo_LeavesDateAndUrlEmpty_WhenTheyAreUnreadable()
    {
        // Arrange
        ReleaseInfoDto dto = new() { Version = "6000.3.30f1", Changeset = "2fdaaa454674", ReleaseDate = "soon", ReleaseNotesUrl = "not a url" };

        // Act
        ReleaseInfo? info = dto.MapToReleaseInfo();

        // Assert
        Assert.NotNull(info);
        Assert.Null(info.ReleaseDate);
        Assert.Null(info.ReleaseNotesUrl);
        Assert.Equal(string.Empty, info.Stream);
    }

    [Fact]
    public void MapToRunningEditor_LeavesTheVersionUnknown_WhenTheCliDoesNotKnowIt()
    {
        // Arrange
        RunningEditorDto dto = new() { Pid = 7, ProjectPath = " ", EditorVersion = null };

        // Act
        RunningEditor editor = dto.MapToRunningEditor();

        // Assert
        Assert.Equal(7, editor.ProcessId);
        Assert.Null(editor.ProjectPath);
        Assert.Null(editor.EditorVersion);
    }

    [Fact]
    public void MapToReleaseSummary_ReturnsNull_WhenTheVersionIsUnreadable()
    {
        // Arrange
        ReleaseSummaryDto dto = new() { Version = "latest" };

        // Act
        ReleaseSummary? summary = dto.MapToReleaseSummary();

        // Assert
        Assert.Null(summary);
    }

    [Fact]
    public void MapToOperationError_UsesAFallbackMessage_WhenTheCliGaveNoError()
    {
        // Act
        Domain.Results.OperationError error = ((CliErrorDto?)null).MapToOperationError(9, "install");

        // Assert
        Assert.Equal(Domain.Results.ErrorKind.Busy, error.Kind);
        Assert.Contains("exit code 9", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(7, Domain.Results.ErrorKind.NetworkUnavailable)]
    [InlineData(14, Domain.Results.ErrorKind.Timeout)]
    [InlineData(6, Domain.Results.ErrorKind.Failed)]
    [InlineData(1, Domain.Results.ErrorKind.Failed)]
    public void MapToOperationError_MapsTheExitCode_WhenTheErrorCodeIsGeneric(int exitCode, Domain.Results.ErrorKind expected)
    {
        // Arrange
        CliErrorDto dto = new() { Code = "COMMAND_FAILED", Message = "m" };

        // Act
        Domain.Results.OperationError error = dto.MapToOperationError(exitCode, "x");

        // Assert
        Assert.Equal(expected, error.Kind);
        Assert.Equal("COMMAND_FAILED", error.Code);
    }
}
