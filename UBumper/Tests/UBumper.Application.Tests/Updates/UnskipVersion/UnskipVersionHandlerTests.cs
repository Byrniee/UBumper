using Moq;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Abstractions.Updates.UnskipVersion;
using UBumper.Application.Updates.UnskipVersion;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.UnskipVersion;

public sealed class UnskipVersionHandlerTests
{
    private readonly Mock<IUpdateStateStore> _store = new();
    private readonly Mock<IUpdateCheckTrigger> _trigger = new();
    private UpdateState? _saved;

    public UnskipVersionHandlerTests()
    {
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
        _trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_DropsTheSkipAndStartsACheck_WhenTheVersionIsSkipped()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSkipped(V("6000.3.30f1")).WithSkipped(V("2022.3.62f3")));

        // Act
        OperationResult<UnskipVersionResponse> result = await CreateHandler().HandleAsync(new UnskipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.CheckStarted);
        Assert.NotNull(_saved);
        Assert.False(_saved.IsSkipped(V("6000.3.30f1")));
        Assert.True(_saved.IsSkipped(V("2022.3.62f3")));
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_SucceedsWithoutAStartedCheck_WhenACheckIsAlreadyRunning()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSkipped(V("6000.3.30f1")));
        _trigger.Setup(trigger => trigger.RequestCheck()).Returns(false);

        // Act
        OperationResult<UnskipVersionResponse> result = await CreateHandler().HandleAsync(new UnskipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.CheckStarted);
    }

    [Fact]
    public async Task HandleAsync_FailsWithNotFound_WhenTheVersionIsNotSkipped()
    {
        // Arrange
        GivenState(UpdateState.Empty);

        // Act
        OperationResult<UnskipVersionResponse> result = await CreateHandler().HandleAsync(new UnskipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
        Assert.Null(_saved);
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutACheck_WhenTheStateCannotBeSaved()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSkipped(V("6000.3.30f1")));
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "read-only"));

        // Act
        OperationResult<UnskipVersionResponse> result = await CreateHandler().HandleAsync(new UnskipVersionRequest(V("6000.3.30f1")), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("read-only", result.Error.Message);
        _trigger.Verify(trigger => trigger.RequestCheck(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsAsInvalid_WhenTheVersionIsMissing()
    {
        // Act
        OperationResult<UnskipVersionResponse> result = await CreateHandler().HandleAsync(new UnskipVersionRequest(null!), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
    }

    private void GivenState(UpdateState state)
    {
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UpdateState>.Success(state));
    }

    private UnskipVersionHandler CreateHandler()
    {
        return new UnskipVersionHandler(new UnskipVersionValidator(), _store.Object, _trigger.Object);
    }
}
