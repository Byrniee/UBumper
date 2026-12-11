using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UBumper.Domain.Results;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Tests.Process;

public sealed class ProcessCliRunnerTests
{
    [Fact]
    public async Task RunAsync_ReturnsCliNotFound_WhenUnityIsNotInstalled()
    {
        // Arrange
        Mock<IUnityExecutableLocator> locator = new();
        locator.Setup(l => l.Locate()).Returns((string?)null);
        ProcessCliRunner runner = new(locator.Object, NullLogger<ProcessCliRunner>.Instance);

        // Act
        OperationResult<CliProcessResult> result = await runner.RunAsync(["editors"], TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
    }

    [Fact]
    public async Task RunAsync_ReturnsCliNotFound_WhenTheExecutableCannotBeStarted()
    {
        // Arrange
        Mock<IUnityExecutableLocator> locator = new();
        locator.Setup(l => l.Locate()).Returns(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "unity"));
        ProcessCliRunner runner = new(locator.Object, NullLogger<ProcessCliRunner>.Instance);

        // Act
        OperationResult<CliProcessResult> result = await runner.RunAsync(["editors"], TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
    }

    [Fact]
    public async Task RunStreamingAsync_ReturnsCliNotFound_WhenUnityIsNotInstalled()
    {
        // Arrange
        Mock<IUnityExecutableLocator> locator = new();
        locator.Setup(l => l.Locate()).Returns((string?)null);
        ProcessCliRunner runner = new(locator.Object, NullLogger<ProcessCliRunner>.Instance);
        List<string> lines = [];

        // Act
        OperationResult<CliProcessResult> result = await runner.RunStreamingAsync(["install", "6000.3.30f1"], lines.Add, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
        Assert.Empty(lines);
    }
}
