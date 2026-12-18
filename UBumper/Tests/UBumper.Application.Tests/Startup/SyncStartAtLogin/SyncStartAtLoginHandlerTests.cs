using Moq;
using UBumper.Abstractions.Startup.SyncStartAtLogin;
using UBumper.Application.Startup;
using UBumper.Application.Startup.SyncStartAtLogin;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Tests.Startup.SyncStartAtLogin;

public sealed class SyncStartAtLoginHandlerTests
{
    private readonly Mock<IPreferencesStore> _store = new();
    private readonly FakeStartAtLoginEntry _entry = new();
    private readonly FakeDataFolder _dataFolder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_RepairsTheEntry_WhenTheSettingIsOnAndTheEntryIsStale()
    {
        // Arrange
        GivenStartAtLogin(true);
        _entry.State = StartAtLoginEntryState.Stale;

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new SyncStartAtLoginResponse(true, true), result.Value);
        Assert.Equal(StartAtLoginEntryState.Current, _entry.State);
    }

    [Fact]
    public async Task HandleAsync_RemovesTheEntry_WhenTheSettingIsOffAndAnEntryIsLeft()
    {
        // Arrange
        GivenStartAtLogin(false);
        _entry.State = StartAtLoginEntryState.Stale;

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new SyncStartAtLoginResponse(false, true), result.Value);
        Assert.Equal(StartAtLoginEntryState.None, _entry.State);
    }

    [Fact]
    public async Task HandleAsync_ChangesNothing_WhenTheEntryAlreadyMatches()
    {
        // Arrange
        GivenStartAtLogin(true);
        _entry.State = StartAtLoginEntryState.Current;

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.Changed);
        Assert.Equal(0, _entry.Writes);
        Assert.Equal(0, _entry.Removes);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheEntryCannotBeWritten()
    {
        // Arrange
        GivenStartAtLogin(true);
        _entry.WriteError = new OperationError(ErrorKind.Failed, "denied");

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("denied", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_FailsWithoutTouchingTheEntry_WhenTheSettingsCannotBeLoaded()
    {
        // Arrange
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Failure(ErrorKind.Failed, "disk"));

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk", result.Error.Message);
        Assert.Equal(0, _entry.Writes + _entry.Removes);
    }

    [Fact]
    public async Task HandleAsync_LeavesTheEntryAlone_WhenTheDataFolderIsOverridden()
    {
        // Arrange
        GivenStartAtLogin(false);
        _entry.State = StartAtLoginEntryState.Current;
        _dataFolder.IsOverridden = true;

        // Act
        OperationResult<SyncStartAtLoginResponse> result = await CreateHandler().HandleAsync(new SyncStartAtLoginRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.Changed);
        Assert.Equal(0, _entry.Removes);
        Assert.Equal(StartAtLoginEntryState.Current, _entry.State);
    }

    private void GivenStartAtLogin(bool enabled)
    {
        _store
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Success(UserPreferences.Default with { StartAtLogin = enabled }));
    }

    private SyncStartAtLoginHandler CreateHandler()
    {
        return new SyncStartAtLoginHandler(new SyncStartAtLoginValidator(), _store.Object, new StartAtLoginApplier(_entry, _dataFolder));
    }
}
