using Moq;
using UBumper.Abstractions.Updates.ListHiddenUpdates;
using UBumper.Application.Tests.TestSupport;
using UBumper.Application.Updates.ListHiddenUpdates;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.ListHiddenUpdates;

public sealed class ListHiddenUpdatesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUpdateStateStore> _store = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_ListsSkipsNewestFirstAndRunningSnoozesSoonestFirst_WhenSomeAreHidden()
    {
        // Arrange
        UpdateState state = new(
            [V("2022.3.62f3"), V("6000.3.30f1")],
            [
                new KeyValuePair<Domain.Versions.EditorVersion, DateTimeOffset>(V("6000.3.29f1"), Now.AddHours(5)),
                new KeyValuePair<Domain.Versions.EditorVersion, DateTimeOffset>(V("6000.0.60f1"), Now.AddHours(1)),
                new KeyValuePair<Domain.Versions.EditorVersion, DateTimeOffset>(V("6000.1.10f1"), Now.AddHours(-1)),
            ],
            []);
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UpdateState>.Success(state));
        ListHiddenUpdatesHandler handler = new(new ListHiddenUpdatesValidator(), _store.Object, new FakeTimeProvider(Now));

        // Act
        OperationResult<ListHiddenUpdatesResponse> result = await handler.HandleAsync(new ListHiddenUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([V("6000.3.30f1"), V("2022.3.62f3")], result.Value.SkippedVersions);
        Assert.Equal(
            [new SnoozedUpdate(V("6000.0.60f1"), Now.AddHours(1)), new SnoozedUpdate(V("6000.3.29f1"), Now.AddHours(5))],
            result.Value.Snoozes);
    }

    [Fact]
    public async Task HandleAsync_ListsSnoozesUntilOpenedAfterTimedOnes_WhenBothArePresent()
    {
        // Arrange
        UpdateState state = UpdateState.Empty
            .WithSnoozeUntilOpened(V("2022.3.62f3"), Now.AddDays(-30))
            .WithSnooze(V("6000.3.30f1"), Now.AddHours(1), Now);
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UpdateState>.Success(state));
        ListHiddenUpdatesHandler handler = new(new ListHiddenUpdatesValidator(), _store.Object, new FakeTimeProvider(Now));

        // Act
        OperationResult<ListHiddenUpdatesResponse> result = await handler.HandleAsync(new ListHiddenUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            [new SnoozedUpdate(V("6000.3.30f1"), Now.AddHours(1)), new SnoozedUpdate(V("2022.3.62f3"), null)],
            result.Value.Snoozes);
    }

    [Fact]
    public async Task HandleAsync_ListsThePinnedProjectsInOrder_WhenSomeArePinned()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithPinned("C:/Projects/Racer", true).WithPinned("C:/Projects/Kiosk", true);
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UpdateState>.Success(state));
        ListHiddenUpdatesHandler handler = new(new ListHiddenUpdatesValidator(), _store.Object, new FakeTimeProvider(Now));

        // Act
        OperationResult<ListHiddenUpdatesResponse> result = await handler.HandleAsync(new ListHiddenUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["C:/Projects/Kiosk", "C:/Projects/Racer"], result.Value.PinnedProjects);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheStateCannotBeLoaded()
    {
        // Arrange
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Failure(ErrorKind.Failed, "disk"));
        ListHiddenUpdatesHandler handler = new(new ListHiddenUpdatesValidator(), _store.Object, new FakeTimeProvider(Now));

        // Act
        OperationResult<ListHiddenUpdatesResponse> result = await handler.HandleAsync(new ListHiddenUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk", result.Error.Message);
    }
}
