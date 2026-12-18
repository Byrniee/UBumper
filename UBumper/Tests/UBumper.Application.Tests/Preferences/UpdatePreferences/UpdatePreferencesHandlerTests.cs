using Moq;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Application.Preferences.UpdatePreferences;
using UBumper.Application.Startup;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Tests.Preferences.UpdatePreferences;

public sealed class UpdatePreferencesHandlerTests
{
    private readonly Mock<IPreferencesStore> _store = new();
    private readonly Mock<IUpdateScheduleNotifier> _scheduleNotifier = new();
    private readonly FakeStartAtLoginEntry _entry = new();
    private readonly FakeDataFolder _dataFolder = new();
    private UserPreferences _stored = UserPreferences.Default;
    private UserPreferences? _saved;

    public UpdatePreferencesHandlerTests()
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => OperationResult<UserPreferences>.Success(_stored));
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

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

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
        UpdatePreferencesRequest request = new(TimeSpan.FromMinutes(minutes), true, UpgradeMode.Quick, true, true);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(0, _entry.Writes);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheUpgradeModeIsUnknown()
    {
        // Arrange
        UpdatePreferencesRequest request = new(TimeSpan.FromHours(6), true, (UpgradeMode)7, false, true);

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_SavesTheThemeAndAccent_WhenTheyAreValid()
    {
        // Arrange
        UpdatePreferencesRequest request = Request(startAtLogin: false) with { Theme = AppTheme.Dark, AccentColour = "#4F46E5" };
        UserPreferences? saved = null;
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()))
            .Callback((UserPreferences preferences, CancellationToken _) => saved = preferences)
            .ReturnsAsync(OperationResult.Success());

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(saved);
        Assert.Equal(AppTheme.Dark, saved.Theme);
        Assert.Equal("#4F46E5", saved.AccentColour);
    }

    [Theory]
    [InlineData("teal")]
    [InlineData("#12345")]
    [InlineData("")]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheAccentIsNotAHexColour(string accent)
    {
        // Arrange
        UpdatePreferencesRequest request = Request(startAtLogin: false) with { AccentColour = accent };

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheThemeIsUnknown()
    {
        // Arrange
        UpdatePreferencesRequest request = Request(startAtLogin: false) with { Theme = (AppTheme)9 };

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(request, Token);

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

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: false), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("read-only", result.Error.Message);
    }

    [Fact]
    public async Task HandleAsync_WritesTheStartAtLoginEntry_WhenStartAtLoginIsTurnedOn()
    {
        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: true), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.Current, _entry.State);
        Assert.True(_saved?.StartAtLogin);
    }

    [Fact]
    public async Task HandleAsync_RemovesTheStartAtLoginEntry_WhenStartAtLoginIsTurnedOff()
    {
        // Arrange
        _stored = UserPreferences.Default with { StartAtLogin = true };
        _entry.State = StartAtLoginEntryState.Current;

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: false), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.None, _entry.State);
        Assert.False(_saved?.StartAtLogin);
    }

    [Fact]
    public async Task HandleAsync_ReplacesAStaleEntry_WhenStartAtLoginStaysOn()
    {
        // Arrange
        _stored = UserPreferences.Default with { StartAtLogin = true };
        _entry.State = StartAtLoginEntryState.Stale;

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: true), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, _entry.Writes);
        Assert.Equal(StartAtLoginEntryState.Current, _entry.State);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutSaving_WhenTheStartAtLoginEntryCannotBeWritten()
    {
        // Arrange
        _entry.WriteError = new OperationError(ErrorKind.Failed, "Access is denied.");

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: true), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Could not turn on start at login: Access is denied.", result.Error.Message);
        _store.Verify(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()), Times.Never);
        _scheduleNotifier.Verify(notifier => notifier.PollIntervalChanged(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PutsTheEntryBack_WhenTheSettingsCannotBeSavedAfterChangingIt()
    {
        // Arrange
        _store
            .Setup(store => store.SaveAsync(It.IsAny<UserPreferences>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "read-only"));

        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: true), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(1, _entry.Writes);
        Assert.Equal(1, _entry.Removes);
        Assert.Equal(StartAtLoginEntryState.None, _entry.State);
    }

    [Fact]
    public async Task HandleAsync_TellsTheScheduler_WhenThePollIntervalChanged()
    {
        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: false, hours: 1), Token);

        // Assert
        Assert.True(result.IsSuccess);
        _scheduleNotifier.Verify(notifier => notifier.PollIntervalChanged(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_DoesNotTellTheScheduler_WhenThePollIntervalIsUnchanged()
    {
        // Act
        OperationResult<UpdatePreferencesResponse> result = await CreateHandler().HandleAsync(Request(startAtLogin: false, hours: 6), Token);

        // Assert
        Assert.True(result.IsSuccess);
        _scheduleNotifier.Verify(notifier => notifier.PollIntervalChanged(), Times.Never);
    }

    private static UpdatePreferencesRequest Request(bool startAtLogin, int hours = 6)
    {
        return new UpdatePreferencesRequest(TimeSpan.FromHours(hours), true, UpgradeMode.Quick, startAtLogin, true);
    }

    private UpdatePreferencesHandler CreateHandler()
    {
        return new UpdatePreferencesHandler(new UpdatePreferencesValidator(), _store.Object, new StartAtLoginApplier(_entry, _dataFolder), _scheduleNotifier.Object);
    }
}
