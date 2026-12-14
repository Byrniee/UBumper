using Moq;
using UBumper.Abstractions.Updates.SnoozeUpdate;
using UBumper.Application.Tests.TestSupport;
using UBumper.Application.Updates.SnoozeUpdate;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.SnoozeUpdate;

public sealed class SnoozeUpdateHandlerTests
{
    // A fixed UTC+1 zone without daylight saving, so the expected times do not depend on the machine running the tests.
    private static readonly TimeZoneInfo PlusOne = TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1");
    private static readonly TimeZoneInfo MinusFive = TimeZoneInfo.CreateCustomTimeZone("Test-5", TimeSpan.FromHours(-5), "Test-5", "Test-5");

    private readonly Mock<IUpdateStateStore> _store = new();
    private UpdateState? _saved;

    public SnoozeUpdateHandlerTests()
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(UpdateState.Empty));
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .Callback((UpdateState state, CancellationToken _) => _saved = state)
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_SnoozesForOneHour_WhenOneHourIsChosen()
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, 11, 0, 0, TimeSpan.Zero);
        SnoozeUpdateHandler handler = CreateHandler(now, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.OneHour), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(now.AddHours(1), result.Value.Until);
        Assert.NotNull(_saved);
        Assert.Equal(now.AddHours(1), _saved.Snoozes[V("6000.3.30f1")]);
    }

    [Fact]
    public async Task HandleAsync_SnoozesUntilEightLocal_WhenTonightIsChosenBeforeEight()
    {
        // Arrange: 12:00 local.
        DateTimeOffset now = new(2026, 12, 10, 11, 0, 0, TimeSpan.Zero);
        SnoozeUpdateHandler handler = CreateHandler(now, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.Tonight), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 19, 0, 0, TimeSpan.Zero), result.Value.Until);
    }

    [Theory]
    [InlineData(19)] // 20:00 local exactly
    [InlineData(21)] // 22:00 local
    public async Task HandleAsync_SnoozesForOneHour_WhenTonightIsChosenAtOrAfterEight(int utcHour)
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, utcHour, 0, 0, TimeSpan.Zero);
        SnoozeUpdateHandler handler = CreateHandler(now, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.Tonight), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(now.AddHours(1), result.Value.Until);
    }

    [Fact]
    public async Task HandleAsync_SnoozesUntilNineLocalTomorrow_WhenTomorrowIsChosen()
    {
        // Arrange: 03:00 UTC on 10 December is 22:00 local on 9 December, so "tomorrow" is 10 December.
        DateTimeOffset now = new(2026, 12, 10, 3, 0, 0, TimeSpan.Zero);
        SnoozeUpdateHandler handler = CreateHandler(now, MinusFive);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.Tomorrow), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 14, 0, 0, TimeSpan.Zero), result.Value.Until);
    }

    [Fact]
    public async Task HandleAsync_SnoozesWithNoEndTime_WhenUntilAProjectIsOpenedIsChosen()
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, 11, 0, 0, TimeSpan.Zero);
        SnoozeUpdateHandler handler = CreateHandler(now, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.UntilProjectOpened), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Until);
        Assert.NotNull(_saved);
        Assert.Empty(_saved.Snoozes);
        Assert.Equal(now, _saved.SnoozesUntilOpened[V("6000.3.30f1")]);
    }

    [Fact]
    public async Task HandleAsync_ReplacesTheSnoozeAndDropsExpiredOnes_WhenAVersionIsSnoozedAgain()
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, 11, 0, 0, TimeSpan.Zero);
        UpdateState existing = UpdateState.Empty
            .WithSnooze(V("6000.3.30f1"), now.AddDays(3), now.AddDays(-1))
            .WithSnooze(V("2022.3.62f3"), now.AddMinutes(-5), now.AddDays(-1));
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(existing));
        SnoozeUpdateHandler handler = CreateHandler(now, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.OneHour), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(_saved);
        KeyValuePair<Domain.Versions.EditorVersion, DateTimeOffset> snooze = Assert.Single(_saved.Snoozes);
        Assert.Equal(V("6000.3.30f1"), snooze.Key);
        Assert.Equal(now.AddHours(1), snooze.Value);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheDurationIsUnknown()
    {
        // Arrange
        SnoozeUpdateHandler handler = CreateHandler(DateTimeOffset.UnixEpoch, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), (SnoozeDuration)42), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheTargetIsMissing()
    {
        // Arrange
        SnoozeUpdateHandler handler = CreateHandler(DateTimeOffset.UnixEpoch, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(null!, SnoozeDuration.OneHour), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheStateCannotBeSaved()
    {
        // Arrange
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "disk full"));
        SnoozeUpdateHandler handler = CreateHandler(DateTimeOffset.UnixEpoch, PlusOne);

        // Act
        OperationResult<SnoozeUpdateResponse> result = await handler.HandleAsync(new SnoozeUpdateRequest(V("6000.3.30f1"), SnoozeDuration.OneHour), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk full", result.Error.Message);
    }

    private SnoozeUpdateHandler CreateHandler(DateTimeOffset now, TimeZoneInfo zone)
    {
        return new SnoozeUpdateHandler(new SnoozeUpdateValidator(), _store.Object, new FakeTimeProvider(now, zone));
    }
}
