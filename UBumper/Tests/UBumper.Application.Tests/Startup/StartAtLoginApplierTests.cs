using UBumper.Application.Startup;
using UBumper.Application.Tests.TestSupport;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Application.Tests.Startup;

public sealed class StartAtLoginApplierTests
{
    private readonly FakeStartAtLoginEntry _entry = new();
    private readonly FakeDataFolder _dataFolder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(StartAtLoginEntryState.None)]
    [InlineData(StartAtLoginEntryState.Stale)]
    public async Task ApplyAsync_WritesTheEntry_WhenTurningOnAndTheEntryIsNotCurrent(StartAtLoginEntryState state)
    {
        // Arrange
        _entry.State = state;
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(true, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
        Assert.Equal(1, _entry.Writes);
        Assert.Equal(StartAtLoginEntryState.Current, _entry.State);
    }

    [Fact]
    public async Task ApplyAsync_LeavesTheEntryAlone_WhenTurningOnAndTheEntryIsCurrent()
    {
        // Arrange
        _entry.State = StartAtLoginEntryState.Current;
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(true, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value);
        Assert.Equal(0, _entry.Writes);
    }

    [Theory]
    [InlineData(StartAtLoginEntryState.Current)]
    [InlineData(StartAtLoginEntryState.Stale)]
    public async Task ApplyAsync_RemovesTheEntry_WhenTurningOffAndThereIsOne(StartAtLoginEntryState state)
    {
        // Arrange
        _entry.State = state;
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(false, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
        Assert.Equal(1, _entry.Removes);
        Assert.Equal(StartAtLoginEntryState.None, _entry.State);
    }

    [Fact]
    public async Task ApplyAsync_LeavesTheEntryAlone_WhenTurningOffAndThereIsNone()
    {
        // Arrange
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(false, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value);
        Assert.Equal(0, _entry.Removes);
    }

    [Fact]
    public async Task ApplyAsync_FailsWithAClearMessage_WhenTheEntryCannotBeWritten()
    {
        // Arrange
        _entry.WriteError = new OperationError(ErrorKind.Failed, "Access is denied.");
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(true, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Could not turn on start at login: Access is denied.", result.Error.Message);
    }

    [Fact]
    public async Task ApplyAsync_FailsWithAClearMessage_WhenTheEntryCannotBeRemoved()
    {
        // Arrange
        _entry.State = StartAtLoginEntryState.Current;
        _entry.RemoveError = new OperationError(ErrorKind.Failed, "Access is denied.");
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(false, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Could not turn off start at login: Access is denied.", result.Error.Message);
    }

    [Fact]
    public async Task ApplyAsync_FailsWithoutWriting_WhenTheEntryCannotBeRead()
    {
        // Arrange
        _entry.ReadError = new OperationError(ErrorKind.Failed, "broken");
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(true, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Could not read the start-at-login entry: broken", result.Error.Message);
        Assert.Equal(0, _entry.Writes);
    }

    [Theory]
    [InlineData(true, StartAtLoginEntryState.Stale)]
    [InlineData(false, StartAtLoginEntryState.Current)]
    public async Task ApplyAsync_LeavesTheEntryAlone_WhenTheDataFolderIsOverridden(bool enabled, StartAtLoginEntryState state)
    {
        // Arrange
        _entry.State = state;
        _dataFolder.IsOverridden = true;
        StartAtLoginApplier applier = new(_entry, _dataFolder);

        // Act
        OperationResult<bool> result = await applier.ApplyAsync(enabled, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value);
        Assert.Equal(0, _entry.Writes + _entry.Removes);
        Assert.Equal(state, _entry.State);
    }
}
