using Moq;
using UBumper.Abstractions.Updates.SkipVersion;
using UBumper.Application.Updates.SkipVersion;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.SkipVersion;

public sealed class SkipVersionHandlerTests
{
    private readonly Mock<IUpdateStateStore> _store = new();
    private UpdateState? _saved;

    public SkipVersionHandlerTests()
    {
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_SavesTheSkipAndDropsItsSnooze_WhenTheVersionWasSnoozed()
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        UpdateState existing = UpdateState.Empty
            .WithSkipped(V("2022.3.62f2"))
            .WithSnooze(V("6000.3.30f1"), now.AddHours(1), now);
        GivenState(existing);
        SkipVersionHandler handler = new(new SkipVersionValidator(), _store.Object);

        // Act
        OperationResult<SkipVersionResponse> result = await handler.HandleAsync(new SkipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("6000.3.30f1"), result.Value.Version);
        Assert.NotNull(_saved);
        Assert.True(_saved.IsSkipped(V("6000.3.30f1")));
        Assert.True(_saved.IsSkipped(V("2022.3.62f2")));
        Assert.Empty(_saved.Snoozes);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheVersionIsMissing()
    {
        // Arrange
        GivenState(UpdateState.Empty);
        SkipVersionHandler handler = new(new SkipVersionValidator(), _store.Object);

        // Act
        OperationResult<SkipVersionResponse> result = await handler.HandleAsync(new SkipVersionRequest(null!), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheStateCannotBeLoaded()
    {
        // Arrange
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Failure(ErrorKind.Failed, "locked"));
        SkipVersionHandler handler = new(new SkipVersionValidator(), _store.Object);

        // Act
        OperationResult<SkipVersionResponse> result = await handler.HandleAsync(new SkipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("locked", result.Error.Message);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void GivenState(UpdateState state)
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(state));
    }
}
