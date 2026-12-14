using Moq;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnsnoozeUpdate;
using UBumper.Application.Tests.TestSupport;
using UBumper.Application.Updates.UnsnoozeUpdate;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.UnsnoozeUpdate;

public sealed class UnsnoozeUpdateHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUpdateStateStore> _store = new();
    private readonly Mock<IUpdateCheckTrigger> _trigger = new();
    private UpdateState? _saved;

    public UnsnoozeUpdateHandlerTests()
    {
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
        _trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_EndsTheSnoozeAndStartsACheck_WhenTheVersionIsSnoozed()
    {
        // Arrange
        GivenState(UpdateState.Empty
            .WithSnooze(V("6000.3.30f1"), Now.AddHours(3), Now)
            .WithSnooze(V("2022.3.62f3"), Now.AddHours(5), Now)
            .WithSkipped(V("6000.0.60f1")));

        // Act
        OperationResult<UnsnoozeUpdateResponse> result = await CreateHandler().HandleAsync(new UnsnoozeUpdateRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.CheckStarted);
        Assert.NotNull(_saved);
        Assert.False(_saved.IsSnoozed(V("6000.3.30f1"), Now));
        Assert.True(_saved.IsSnoozed(V("2022.3.62f3"), Now));
        Assert.True(_saved.IsSkipped(V("6000.0.60f1")));
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_EndsTheSnooze_WhenItWaitsForAProjectToBeOpened()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSnoozeUntilOpened(V("6000.3.30f1"), Now.AddDays(-30)));

        // Act
        OperationResult<UnsnoozeUpdateResponse> result = await CreateHandler().HandleAsync(new UnsnoozeUpdateRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(_saved);
        Assert.Empty(_saved.SnoozesUntilOpened);
    }

    [Fact]
    public async Task HandleAsync_FailsWithNotFound_WhenTheSnoozeHasEnded()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSnooze(V("6000.3.30f1"), Now.AddHours(-1), Now.AddHours(-2)));

        // Act
        OperationResult<UnsnoozeUpdateResponse> result = await CreateHandler().HandleAsync(new UnsnoozeUpdateRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Null(_saved);
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutACheck_WhenTheStateCannotBeLoaded()
    {
        // Arrange
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Failure(ErrorKind.Failed, "disk"));

        // Act
        OperationResult<UnsnoozeUpdateResponse> result = await CreateHandler().HandleAsync(new UnsnoozeUpdateRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk", result.Error.Message);
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Never);
    }

    private void GivenState(UpdateState state)
    {
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UpdateState>.Success(state));
    }

    private UnsnoozeUpdateHandler CreateHandler()
    {
        return new UnsnoozeUpdateHandler(new UnsnoozeUpdateValidator(), _store.Object, _trigger.Object, new FakeTimeProvider(Now));
    }
}
