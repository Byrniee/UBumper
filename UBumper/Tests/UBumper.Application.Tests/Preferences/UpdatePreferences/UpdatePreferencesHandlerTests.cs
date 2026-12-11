using Moq;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Application.Preferences.UpdatePreferences;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;

namespace UBumper.Application.Tests.Preferences.UpdatePreferences;

public sealed class UpdatePreferencesHandlerTests
{
    private readonly Mock<IPreferencesStore> _store = new();
    private UserPreferences? _saved;

    public UpdatePreferencesHandlerTests()
    {
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()))
            .Callback((UserPreferences preferences, CancellationToken _) => _saved = preferences)
            .ReturnsAsync(OperationResult.Success());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(60)]
    [InlineData(6 * 60)]
    [InlineData(7 * 24 * 60)]
    public async Task HandleAsync_SavesTheSettings_WhenThePollIntervalIsWithinRange(int minutes)
    {
        // Arrange
        UpdatePreferencesRequest request = new(TimeSpan.FromMinutes(minutes), false, UpgradeMode.Full, true, false);
        UpdatePreferencesHandler handler = new(new UpdatePreferencesValidator(), _store.Object);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await handler.HandleAsync(request, Token);

        // Assert
        Assert.True(result.IsSuccess);
        UserPreferences expected = new(TimeSpan.FromMinutes(minutes), false, UpgradeMode.Full, true, false);
        Assert.Equal(expected, result.Value.Preferences);
        Assert.Equal(expected, _saved);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(59)]
    [InlineData((7 * 24 * 60) + 1)]
    public async Task HandleAsync_FailsWithoutSaving_WhenThePollIntervalIsOutOfRange(int minutes)
    {
        // Arrange
        UpdatePreferencesRequest request = new(TimeSpan.FromMinutes(minutes), true, UpgradeMode.Quick, false, true);
        UpdatePreferencesHandler handler = new(new UpdatePreferencesValidator(), _store.Object);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await handler.HandleAsync(request, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheUpgradeModeIsUnknown()
    {
        // Arrange
        UpdatePreferencesRequest request = new(TimeSpan.FromHours(6), true, (UpgradeMode)7, false, true);
        UpdatePreferencesHandler handler = new(new UpdatePreferencesValidator(), _store.Object);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await handler.HandleAsync(request, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheStoreCannotSave()
    {
        // Arrange
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "read-only"));
        UpdatePreferencesHandler handler = new(new UpdatePreferencesValidator(), _store.Object);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await handler.HandleAsync(new UpdatePreferencesRequest(TimeSpan.FromHours(6), true, UpgradeMode.Quick, false, true), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("read-only", result.Error.Message);
    }
}
