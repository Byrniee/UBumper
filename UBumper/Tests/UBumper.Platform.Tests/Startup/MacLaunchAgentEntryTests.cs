using System.Xml.Linq;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;
using UBumper.Platform.Startup;
using UBumper.Platform.Tests.TestSupport;

namespace UBumper.Platform.Tests.Startup;

public sealed class MacLaunchAgentEntryTests : IDisposable
{
    private readonly TempDirectory _folder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WriteAsync_CreatesARunAtLoadLaunchAgent_WhenThereIsNone()
    {
        // Arrange
        string executable = Options.Executable("U&Bumper");
        MacLaunchAgentEntry entry = new(Options.For(_folder, executable));

        // Act
        OperationResult written = await entry.WriteAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(written.IsSuccess);
        Assert.Equal(_folder.Combine("LaunchAgents", "com.byrniee.ubumper.plist"), entry.FilePath);
        XElement dict = XDocument.Load(entry.FilePath).Root!.Element("dict")!;
        List<XElement> items = dict.Elements().ToList();
        Assert.Equal("com.byrniee.ubumper", ValueAfter(items, "Label").Value);
        Assert.Equal(executable, ValueAfter(items, "ProgramArguments").Element("string")!.Value);
        Assert.Equal("true", ValueAfter(items, "RunAtLoad").Name.LocalName);
        Assert.Equal(StartAtLoginEntryState.Current, state.Value);
    }

    [Fact]
    public async Task GetStateAsync_ReturnsStale_WhenTheAgentStartsAnotherExecutable()
    {
        // Arrange
        await new MacLaunchAgentEntry(Options.For(_folder, Options.Executable("OldUBumper"))).WriteAsync(Token);
        MacLaunchAgentEntry entry = new(Options.For(_folder, Options.Executable()));

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.Equal(StartAtLoginEntryState.Stale, state.Value);
    }

    [Fact]
    public async Task GetStateAsync_ReturnsCurrent_WhenTheFileHasWindowsLineEndings()
    {
        // Arrange
        MacLaunchAgentEntry entry = new(Options.For(_folder, Options.Executable()));
        await entry.WriteAsync(Token);
        string content = await File.ReadAllTextAsync(entry.FilePath, Token);
        await File.WriteAllTextAsync(entry.FilePath, content.ReplaceLineEndings("\r\n"), Token);

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.Equal(StartAtLoginEntryState.Current, state.Value);
    }

    [Fact]
    public async Task RemoveAsync_DeletesTheAgent_WhenThereIsOne()
    {
        // Arrange
        MacLaunchAgentEntry entry = new(Options.For(_folder, Options.Executable()));
        await entry.WriteAsync(Token);

        // Act
        OperationResult removed = await entry.RemoveAsync(Token);

        // Assert
        Assert.True(removed.IsSuccess);
        Assert.False(File.Exists(entry.FilePath));
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private static XElement ValueAfter(List<XElement> items, string key)
    {
        int index = items.FindIndex(item => item.Name == "key" && item.Value == key);
        return items[index + 1];
    }
}
