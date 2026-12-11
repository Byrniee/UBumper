using Moq;
using UBumper.Abstractions.Projects.SetProjectPinned;
using UBumper.Application.Projects.SetProjectPinned;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;

namespace UBumper.Application.Tests.Projects.SetProjectPinned;

public sealed class SetProjectPinnedHandlerTests
{
    private const string Racer = "C:/Projects/Racer";

    private readonly Mock<IUpdateStateStore> _store = new();
    private UpdateState? _saved;

    public SetProjectPinnedHandlerTests()
    {
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_SavesThePin_WhenTheProjectIsNotPinned()
    {
        // Arrange
        GivenState(UpdateState.Empty);

        // Act
        OperationResult<SetProjectPinnedResponse> result = await CreateHandler().HandleAsync(new SetProjectPinnedRequest(Racer, true), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new SetProjectPinnedResponse(Racer, true), result.Value);
        Assert.NotNull(_saved);
        Assert.True(_saved.IsPinned(Racer));
    }

    [Fact]
    public async Task HandleAsync_RemovesThePin_WhenTheProjectIsUnpinned()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithPinned(Racer, true).WithPinned("C:/Projects/Kiosk", true));

        // Act
        OperationResult<SetProjectPinnedResponse> result = await CreateHandler().HandleAsync(new SetProjectPinnedRequest(Racer, false), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(_saved);
        Assert.Equal(["C:/Projects/Kiosk"], _saved.PinnedProjects);
    }

    [Fact]
    public async Task HandleAsync_SucceedsWithoutSaving_WhenThePinIsAlreadyAsAsked()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithPinned(Racer, true));

        // Act
        OperationResult<SetProjectPinnedResponse> result = await CreateHandler().HandleAsync(new SetProjectPinnedRequest(Racer, true), Token);

        // Assert
        Assert.True(result.IsSuccess);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task HandleAsync_FailsWithoutSaving_WhenThePathIsMissing(string? path)
    {
        // Arrange
        GivenState(UpdateState.Empty);

        // Act
        OperationResult<SetProjectPinnedResponse> result = await CreateHandler().HandleAsync(new SetProjectPinnedRequest(path!, true), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheStateCannotBeSaved()
    {
        // Arrange
        GivenState(UpdateState.Empty);
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "disk full"));

        // Act
        OperationResult<SetProjectPinnedResponse> result = await CreateHandler().HandleAsync(new SetProjectPinnedRequest(Racer, true), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk full", result.Error.Message);
    }

    private SetProjectPinnedHandler CreateHandler()
    {
        return new SetProjectPinnedHandler(new SetProjectPinnedValidator(), _store.Object);
    }

    private void GivenState(UpdateState state)
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(state));
    }
}
