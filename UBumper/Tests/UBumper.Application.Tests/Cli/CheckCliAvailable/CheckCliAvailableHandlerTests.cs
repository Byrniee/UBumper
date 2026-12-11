using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Application.Cli.CheckCliAvailable;
using UBumper.Domain.Cli;
using UBumper.Domain.Results;

namespace UBumper.Application.Tests.Cli.CheckCliAvailable;

public sealed class CheckCliAvailableHandlerTests
{
    private readonly Mock<IUnityCliVersionReader> _reader = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("1.3")]
    [InlineData("1.3.0")]
    [InlineData("1.4.2")]
    [InlineData("2.0.0")]
    public async Task HandleAsync_ReturnsAvailable_WhenTheVersionIsAtLeast13(string version)
    {
        // Arrange
        SetVersion(Version.Parse(version));

        // Act
        OperationResult<CheckCliAvailableResponse> result = await CreateHandler().HandleAsync(new CheckCliAvailableRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CliAvailability.Available, result.Value.Availability);
        Assert.True(result.Value.IsAvailable);
        Assert.Equal(Version.Parse(version), result.Value.Version);
    }

    [Theory]
    [InlineData("1.2.9")]
    [InlineData("1.0.0")]
    [InlineData("0.9")]
    public async Task HandleAsync_ReturnsTooOld_WhenTheVersionIsBelow13(string version)
    {
        // Arrange
        SetVersion(Version.Parse(version));

        // Act
        OperationResult<CheckCliAvailableResponse> result = await CreateHandler().HandleAsync(new CheckCliAvailableRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CliAvailability.TooOld, result.Value.Availability);
        Assert.False(result.Value.IsAvailable);
        Assert.Equal(new Version(1, 3), result.Value.MinimumVersion);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenTheCliIsNotInstalled()
    {
        // Arrange
        _reader
            .Setup(reader => reader.GetVersionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<Version>.Failure(ErrorKind.CliNotFound, "not found"));

        // Act
        OperationResult<CheckCliAvailableResponse> result = await CreateHandler().HandleAsync(new CheckCliAvailableRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CliAvailability.NotFound, result.Value.Availability);
        Assert.Null(result.Value.Version);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheVersionCannotBeRead()
    {
        // Arrange
        _reader
            .Setup(reader => reader.GetVersionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<Version>.Failure(ErrorKind.Timeout, "too slow"));

        // Act
        OperationResult<CheckCliAvailableResponse> result = await CreateHandler().HandleAsync(new CheckCliAvailableRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Timeout, result.Error.Kind);
    }

    private CheckCliAvailableHandler CreateHandler()
    {
        return new CheckCliAvailableHandler(new CheckCliAvailableValidator(), _reader.Object);
    }

    private void SetVersion(Version version)
    {
        _reader
            .Setup(reader => reader.GetVersionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<Version>.Success(version));
    }
}
