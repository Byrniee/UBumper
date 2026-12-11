using Moq;
using UBumper.Abstractions.Updates.MarkMinorReleaseNotified;
using UBumper.Application.Updates.MarkMinorReleaseNotified;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;

namespace UBumper.Application.Tests.Updates.MarkMinorReleaseNotified;

public sealed class MarkMinorReleaseNotifiedHandlerTests
{
    private readonly Mock<IUpdateStateStore> _store = new();
    private UpdateState? _saved;

    public MarkMinorReleaseNotifiedHandlerTests()
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(UpdateState.Empty.WithNotifiedMinorRelease(new ReleaseLine(6000, 6))));
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_RecordsTheLineAndKeepsEarlierOnes_WhenTheLineIsValid()
    {
        // Arrange
        MarkMinorReleaseNotifiedHandler handler = new(new MarkMinorReleaseNotifiedValidator(), _store.Object);

        // Act
        OperationResult<MarkMinorReleaseNotifiedResponse> result = await handler.HandleAsync(new MarkMinorReleaseNotifiedRequest(new ReleaseLine(6000, 7)), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(_saved);
        Assert.True(_saved.WasNotified(new ReleaseLine(6000, 7)));
        Assert.True(_saved.WasNotified(new ReleaseLine(6000, 6)));
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(6000, -1)]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheLineIsInvalid(int major, int minor)
    {
        // Arrange
        MarkMinorReleaseNotifiedHandler handler = new(new MarkMinorReleaseNotifiedValidator(), _store.Object);

        // Act
        OperationResult<MarkMinorReleaseNotifiedResponse> result = await handler.HandleAsync(new MarkMinorReleaseNotifiedRequest(new ReleaseLine(major, minor)), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
