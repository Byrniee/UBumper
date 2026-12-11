using Moq;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Application.Preferences.GetPreferences;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Tests.Preferences.GetPreferences;

public sealed class GetPreferencesHandlerTests
{
    private readonly Mock<IPreferencesStore> _store = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_ReturnsTheStoredSettings_WhenTheStoreLoads()
    {
        // Arrange
        UserPreferences stored = UserPreferences.Default with { PollInterval = TimeSpan.FromHours(12), DefaultUpgradeMode = UpgradeMode.Full };
        _store.Setup(store => store.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(OperationResult<UserPreferences>.Success(stored));
        GetPreferencesHandler handler = new(new GetPreferencesValidator(), _store.Object);

        // Act
        OperationResult<GetPreferencesResponse> result = await handler.HandleAsync(new GetPreferencesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(stored, result.Value.Preferences);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheStoreFails()
    {
        // Arrange
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Failure(ErrorKind.Failed, "no access"));
        GetPreferencesHandler handler = new(new GetPreferencesValidator(), _store.Object);

        // Act
        OperationResult<GetPreferencesResponse> result = await handler.HandleAsync(new GetPreferencesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("no access", result.Error.Message);
    }
}
