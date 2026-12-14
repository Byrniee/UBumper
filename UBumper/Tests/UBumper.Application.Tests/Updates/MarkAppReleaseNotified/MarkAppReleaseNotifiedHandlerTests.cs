using Moq;
using UBumper.Abstractions.Updates.MarkAppReleaseNotified;
using UBumper.Application.Updates.MarkAppReleaseNotified;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;

namespace UBumper.Application.Tests.Updates.MarkAppReleaseNotified;

public sealed class MarkAppReleaseNotifiedHandlerTests
{
    private readonly Mock<IUpdateStateStore> _store = new();
    private UpdateState? _saved;

    public MarkAppReleaseNotifiedHandlerTests()
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(UpdateState.Empty.WithNotifiedMinorRelease(new ReleaseLine(6000, 6))));
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
    }

    [Fact]
    public async Task HandleAsync_RecordsTheReleaseAndKeepsTheRest_WhenTheRequestIsValid()
    {
        // Arrange
        MarkAppReleaseNotifiedHandler handler = new(new MarkAppReleaseNotifiedValidator(), _store.Object);

        // Act
        OperationResult<MarkAppReleaseNotifiedResponse> result = await handler.HandleAsync(
            new MarkAppReleaseNotifiedRequest(new AppVersion(1, 1, 0)),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new AppVersion(1, 1, 0), _saved!.NotifiedAppRelease);
        Assert.True(_saved.WasNotified(new ReleaseLine(6000, 6)));
    }
}
