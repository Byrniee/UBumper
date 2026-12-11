using System.Runtime.Versioning;
using Microsoft.Win32;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;
using UBumper.Platform.Startup;
using UBumper.Platform.Tests.TestSupport;

namespace UBumper.Platform.Tests.Startup;

/// <summary>
/// Runs against a throwaway key, <c>HKEY_CURRENT_USER\Software\UBumper.Tests\&lt;guid&gt;</c>, never the real Run key,
/// and deletes it afterwards. Skipped on macOS and Linux.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRunKeyEntryTests : IDisposable
{
    private readonly TempDirectory _folder = new();
    private readonly string _keyPath = Options.TestRegistryRoot + @"\" + Guid.NewGuid().ToString("N");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStateAsync_ReturnsNone_WhenTheKeyDoesNotExist()
    {
        // Arrange
        SkipUnlessWindows();
        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(state.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.None, state.Value);
    }

    [Fact]
    public async Task WriteAsync_StoresTheQuotedExecutablePath_WhenThereIsNoEntry()
    {
        // Arrange
        SkipUnlessWindows();
        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        OperationResult written = await entry.WriteAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(written.IsSuccess);
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath);
        Assert.Equal("\"" + Options.Executable() + "\"", key?.GetValue("UBumper"));
        Assert.Equal(RegistryValueKind.String, key?.GetValueKind("UBumper"));
        Assert.Equal(StartAtLoginEntryState.Current, state.Value);
    }

    [Theory]
    [InlineData("\"C:\\Old\\UBumper.exe\"")]
    [InlineData("C:\\Program Files\\U-Bumper\\UBumper.exe")]
    public async Task GetStateAsync_ReturnsStale_WhenTheValueStartsAnotherOrUnquotedExecutable(string value)
    {
        // Arrange
        SkipUnlessWindows();
        GivenValue(value);
        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.Equal(StartAtLoginEntryState.Stale, state.Value);
    }

    [Fact]
    public async Task WriteAsync_ReplacesTheValue_WhenItStartsAnotherExecutable()
    {
        // Arrange
        SkipUnlessWindows();
        GivenValue("\"C:\\Old\\UBumper.exe\"");
        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        await entry.WriteAsync(Token);

        // Assert
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath);
        Assert.Equal("\"" + Options.Executable() + "\"", key?.GetValue("UBumper"));
    }

    [Fact]
    public async Task RemoveAsync_DeletesOnlyItsValue_WhenThereIsOne()
    {
        // Arrange
        SkipUnlessWindows();
        GivenValue("\"C:\\Old\\UBumper.exe\"");
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath))
        {
            key.SetValue("SomethingElse", "\"C:\\Other\\Other.exe\"");
        }

        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        OperationResult removed = await entry.RemoveAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.True(removed.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.None, state.Value);
        using RegistryKey? after = Registry.CurrentUser.OpenSubKey(_keyPath);
        Assert.Equal("\"C:\\Other\\Other.exe\"", after?.GetValue("SomethingElse"));
    }

    [Fact]
    public async Task RemoveAsync_Succeeds_WhenTheKeyDoesNotExist()
    {
        // Arrange
        SkipUnlessWindows();
        WindowsRunKeyEntry entry = CreateEntry(Options.Executable());

        // Act
        OperationResult removed = await entry.RemoveAsync(Token);

        // Assert
        Assert.True(removed.IsSuccess);
    }

    [Fact]
    public async Task WriteAsync_FailsWithoutAValue_WhenTheExecutableIsUnknown()
    {
        // Arrange
        SkipUnlessWindows();
        WindowsRunKeyEntry entry = CreateEntry(null);

        // Act
        OperationResult written = await entry.WriteAsync(Token);
        OperationResult<StartAtLoginEntryState> state = await entry.GetStateAsync(Token);

        // Assert
        Assert.False(written.IsSuccess);
        Assert.Equal(StartAtLoginEntryState.None, state.Value);
    }

    public void Dispose()
    {
        _folder.Dispose();
        if (OperatingSystem.IsWindows())
        {
            Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);
            using RegistryKey? root = Registry.CurrentUser.OpenSubKey(Options.TestRegistryRoot);
            bool isEmpty = root is not null && root.SubKeyCount == 0 && root.ValueCount == 0;
            root?.Dispose();
            if (isEmpty)
            {
                Registry.CurrentUser.DeleteSubKey(Options.TestRegistryRoot, throwOnMissingSubKey: false);
            }
        }
    }

    private static void SkipUnlessWindows()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Run key exists only on Windows.");
    }

    private WindowsRunKeyEntry CreateEntry(string? executable)
    {
        return new WindowsRunKeyEntry(Options.For(_folder, executable, _keyPath));
    }

    private void GivenValue(string value)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath);
        key.SetValue("UBumper", value);
    }
}
