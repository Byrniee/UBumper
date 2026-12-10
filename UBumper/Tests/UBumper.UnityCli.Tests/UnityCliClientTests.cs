using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Process;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests;

public sealed class UnityCliClientTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task ExecuteAsync_ReturnsNotFoundWithTheCliCode_WhenTheEnvelopeReportsFailureWithExitCode11()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-info-not-found.json", exitCode: 11);

        // Act
        OperationResult<ReleaseInfoDto> result = await cli.Client.ExecuteAsync(
            ["editors", "info", "9999.9.9f9"], UnityCliJsonContext.Default.CliEnvelopeDtoReleaseInfoDto, Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Equal("RELEASE_NOT_FOUND", result.Error.Code);
        Assert.Equal("No release found for version 9999.9.9f9.", result.Error.Message);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidRequest_WhenTheCliRejectsTheArguments()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("error-invalid-args.json", exitCode: 2);

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["editors", "--bogus-flag"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        Assert.Equal("INVALID_COMMAND_ARGS", result.Error.Code);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsNotFound_WhenTheErrorCodeSaysNotInstalled()
    {
        // Arrange
        FakeCli cli = new(6, Fixture.Read("uninstall-not-installed.json"));

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["uninstall", "1999.1.1f1", "--yes"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Equal("EDITOR_NOT_INSTALLED", result.Error.Code);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsFailed_WhenTheEnvelopeReportsFailureButExitCodeIsZero()
    {
        // Arrange
        const string envelope = """{ "success": false, "command": "editors", "data": null, "errors": [], "warnings": [] }""";
        FakeCli cli = new(0, envelope);

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["editors"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Null(result.Error.Code);
        Assert.Contains("editors", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsTheData_WhenTheEnvelopeSucceedsWithANonZeroExitCode()
    {
        // Arrange
        FakeCli cli = new(255, Fixture.Read("editors-installed.json"));

        // Act
        OperationResult<ItemListDto<InstalledEditorDto>> result = await cli.Client.ExecuteAsync(
            ["editors", "--installed"], UnityCliJsonContext.Default.CliEnvelopeDtoItemListDtoInstalledEditorDto, Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value.Items!.Count);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsFailedWithStandardError_WhenStandardOutputIsEmptyAndExitCodeIsNonZero()
    {
        // Arrange
        FakeCli cli = new(6, string.Empty, "Error: something broke\n");

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["editors"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Contains("something broke", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidOutput_WhenStandardOutputIsNotJsonAndExitCodeIsZero()
    {
        // Arrange
        FakeCli cli = new(0, "Unity CLI 1.3.0\nnot json");

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["editors"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidOutput_WhenASuccessfulEnvelopeHasNoData()
    {
        // Arrange
        const string envelope = """{ "success": true, "command": "editors info", "data": null, "errors": [], "warnings": [] }""";
        FakeCli cli = new(0, envelope);

        // Act
        OperationResult<ReleaseInfoDto> result = await cli.Client.ExecuteAsync(
            ["editors", "info", "6000.3.30f1"], UnityCliJsonContext.Default.CliEnvelopeDtoReleaseInfoDto, Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
    }

    [Fact]
    public async Task ExecuteAsync_PassesTheRunnerFailureThrough_WhenTheCliCannotBeRun()
    {
        // Arrange
        FakeCli cli = new(OperationResult<CliProcessResult>.Failure(ErrorKind.Timeout, "too slow"));

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["editors"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Timeout, result.Error.Kind);
        Assert.Equal("too slow", result.Error.Message);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidRequest_WhenWaitIsRefusedOnWindows()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("open-wait-unsupported.json", exitCode: 2);

        // Act
        OperationResult result = await cli.Client.ExecuteAsync(["open", "C:/p", "--wait"], Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        Assert.Equal("OPEN_WAIT_UNSUPPORTED_ON_WINDOWS", result.Error.Code);
    }
}
