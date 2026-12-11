using UBumper.Domain.Results;
using UBumper.Domain.Startup;
using UBumper.Platform.Startup;
using UBumper.Platform.Tests.TestSupport;

namespace UBumper.Platform.Tests.Startup;

public sealed class LinuxAutostartEntryTests : IDisposable
{
    private readonly TempDirectory _folder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStateAsync_ReturnsNone_WhenThereIsNoFile()
    {
        // Arrange
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(state.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.None, state.Value);
    }

    [Fact]
    public async Task WriteAsync_CreatesTheDesktopFileInTheAutostartFolder_WhenThereIsNone()
    {
        // Arrange
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        OperationResult written = await entry.WriteAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(written.IsSuccess);
        Assert.Equal(_folder.Combine("autostart", "ubumper.desktop"), entry.FilePath);
        string content = await File.ReadAllTextAsync(entry.FilePath, Token);
        Assert.StartsWith("[Desktop Entry]\n", content, StringComparison.Ordinal);
        Assert.Contains("Exec=" + LinuxAutostartEntry.QuoteExec(Options.Executable()) + "\n", content, StringComparison.Ordinal);
        Assert.Equal(StartAtLoginEntryState.Current, state.Value);
        Assert.False(File.Exists(entry.FilePath + ".tmp"));
    }

    [Fact]
    public async Task GetStateAsync_ReturnsStale_WhenTheFileStartsAnotherExecutable()
    {
        // Arrange
        await new LinuxAutostartEntry(Options.For(_folder, Options.Executable("OldUBumper"))).WriteAsync(Token);
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.Equal(StartAtLoginEntryState.Stale, state.Value);
    }

    [Fact]
    public async Task WriteAsync_ReplacesTheFile_WhenItStartsAnotherExecutable()
    {
        // Arrange
        await new LinuxAutostartEntry(Options.For(_folder, Options.Executable("OldUBumper"))).WriteAsync(Token);
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        await entry.WriteAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.Equal(StartAtLoginEntryState.Current, state.Value);
        Assert.DoesNotContain("OldUBumper", await File.ReadAllTextAsync(entry.FilePath, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveAsync_DeletesTheFile_WhenThereIsOne()
    {
        // Arrange
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));
        await entry.WriteAsync(Token);

        // Act
        OperationResult removed = await entry.RemoveAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(removed.IsSuccess);
        Assert.False(File.Exists(entry.FilePath));
        Assert.Equal(StartAtLoginEntryState.None, state.Value);
    }

    [Fact]
    public async Task RemoveAsync_Succeeds_WhenTheAutostartFolderDoesNotExist()
    {
        // Arrange
        LinuxAutostartEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        OperationResult removed = await entry.RemoveAsync(Token);

        // Assert
        Assert.True(removed.IsSuccess);
    }

    [Fact]
    public async Task WriteAsync_FailsWithoutAFile_WhenTheExecutableIsUnknown()
    {
        // Arrange
        LinuxAutostartEntry entry = new(Options.For(_folder, null));

        // Act
        OperationResult written = await entry.WriteAsync(Token);

        // Assert
        Assert.False(written.IsSuccess);
        Assert.False(File.Exists(entry.FilePath));
    }

    [Theory]
    [InlineData("/opt/ubumper/UBumper", "\"/opt/ubumper/UBumper\"")]
    [InlineData("/opt/U Bumper/UBumper", "\"/opt/U Bumper/UBumper\"")]
    [InlineData("/opt/a$b`c\"d/UBumper", "\"/opt/a\\\\$b\\\\`c\\\\\"d/UBumper\"")]
    [InlineData("/opt/a\\b/UBumper", "\"/opt/a\\\\\\\\b/UBumper\"")]
    [InlineData("/opt/100%/UBumper", "\"/opt/100%%/UBumper\"")]
    public void QuoteExec_QuotesAndEscapesThePath_AsTheDesktopEntrySpecAsks(string path, string expected)
    {
        // Act
        string quoted = LinuxAutostartEntry.QuoteExec(path);

        // Assert
        Assert.Equal(expected, quoted);
    }

    public void Dispose()
    {
        _folder.Dispose();
    }
}
