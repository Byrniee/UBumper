using Moq;
using UBumper.Domain.Results;
using UBumper.UnityCli.Cli;
using UBumper.UnityCli.Process;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Cli;

public sealed class UnityCliVersionReaderTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetVersionAsync_ReadsTheEnvelope_WhenTheCliPrintsJson()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("version.json");
        UnityCliVersionReader reader = new(cli.Runner.Object);

        // Act
        OperationResult<Version> result = await reader.GetVersionAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new Version(1, 3, 0), result.Value);
        Assert.Equal(["--version"], cli.Arguments);
    }

    [Fact]
    public async Task GetVersionAsync_ReadsPlainText_WhenAnOlderCliIgnoresJson()
    {
        // Arrange
        FakeCli cli = new(0, "1.2.0\n");
        UnityCliVersionReader reader = new(cli.Runner.Object);

        // Act
        OperationResult<Version> result = await reader.GetVersionAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new Version(1, 2, 0), result.Value);
    }

    [Fact]
    public async Task GetVersionAsync_FailsWithCliNotFound_WhenTheCliIsMissing()
    {
        // Arrange
        FakeCli cli = new(OperationResult<CliProcessResult>.Failure(ErrorKind.CliNotFound, "missing"));
        UnityCliVersionReader reader = new(cli.Runner.Object);

        // Act
        OperationResult<Version> result = await reader.GetVersionAsync(Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
    }

    [Fact]
    public async Task GetVersionAsync_FailsWithInvalidOutput_WhenTheOutputHasNoVersion()
    {
        // Arrange
        FakeCli cli = new(2, string.Empty, "error: unexpected argument '--json'");
        UnityCliVersionReader reader = new(cli.Runner.Object);

        // Act
        OperationResult<Version> result = await reader.GetVersionAsync(Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
        Assert.Contains("unexpected argument", result.Error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1.3.0", "1.3.0")]
    [InlineData("v1.3", "1.3")]
    [InlineData("1.4.0-beta.2", "1.4.0")]
    [InlineData("2.0.1.7", "2.0.1.7")]
    public void ParseVersion_ReadsTheNumbers_WhenTheTextStartsWithAVersion(string text, string expected)
    {
        // Act
        Version? version = UnityCliVersionReader.ParseVersion(text);

        // Assert
        Assert.Equal(Version.Parse(expected), version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unity")]
    [InlineData("1")]
    [InlineData("1.2.3.4.5")]
    public void ParseVersion_ReturnsNull_WhenTheTextIsNotAVersion(string? text)
    {
        // Act
        Version? version = UnityCliVersionReader.ParseVersion(text);

        // Assert
        Assert.Null(version);
    }

    [Fact]
    public async Task GetVersionAsync_PassesTheQueryTimeout_WhenRunningTheCli()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("version.json");
        UnityCliVersionReader reader = new(cli.Runner.Object);

        // Act
        await reader.GetVersionAsync(Token);

        // Assert
        cli.Runner.Verify(runner => runner.RunAsync(It.IsAny<IReadOnlyList<string>>(), CliTimeouts.Query, It.IsAny<CancellationToken>()), Times.Once);
    }
}
