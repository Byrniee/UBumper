using Microsoft.Extensions.Logging.Abstractions;
using UBumper.Domain.Results;
using UBumper.Persistence.Files;
using UBumper.Persistence.Json;
using UBumper.Persistence.Tests.TestSupport;

namespace UBumper.Persistence.Tests.Files;

public sealed class JsonFileStoreTests : IDisposable
{
    private const string OriginalContent = "{ \"startAtLogin\": true }";

    private readonly TempDirectory _folder = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public async Task WriteAsync_ReplacesTheFileAndLeavesNoTempFile_WhenTheWriteSucceeds()
    {
        // Arrange
        JsonFileStore<UserPreferencesDocument> store = CreateStore();
        await File.WriteAllTextAsync(store.FilePath, OriginalContent, Token);

        // Act
        OperationResult result = await store.WriteAsync(new UserPreferencesDocument { StartAtLogin = false }, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Contains("\"startAtLogin\": false", await File.ReadAllTextAsync(store.FilePath, Token), StringComparison.Ordinal);
        Assert.Equal([store.FilePath], Directory.GetFiles(_folder.Path));
    }

    [Fact]
    public async Task WriteAsync_FailsAndLeavesTheFileUnchanged_WhenTheTempFileCannotBeWritten()
    {
        // Arrange: a folder where the temp file should go makes the write fail before the file is touched.
        JsonFileStore<UserPreferencesDocument> store = CreateStore();
        await File.WriteAllTextAsync(store.FilePath, OriginalContent, Token);
        Directory.CreateDirectory(store.TempPath);

        // Act
        OperationResult result = await store.WriteAsync(new UserPreferencesDocument { StartAtLogin = false }, Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
        Assert.Equal(OriginalContent, await File.ReadAllTextAsync(store.FilePath, Token));
    }

    [Fact]
    public async Task WriteAsync_OverwritesALeftoverTempFile_WhenAnEarlierWriteWasInterrupted()
    {
        // Arrange
        JsonFileStore<UserPreferencesDocument> store = CreateStore();
        await File.WriteAllTextAsync(store.FilePath, OriginalContent, Token);
        await File.WriteAllTextAsync(store.TempPath, "{ \"startAtLo", Token);

        // Act
        OperationResult<UserPreferencesDocument> before = await store.ReadAsync(Token);
        OperationResult result = await store.WriteAsync(new UserPreferencesDocument { RemoveOldEditors = false }, Token);
        OperationResult<UserPreferencesDocument> after = await store.ReadAsync(Token);

        // Assert
        Assert.True(before.IsSuccess);
        Assert.True(before.Value.StartAtLogin);
        Assert.True(result.IsSuccess);
        Assert.True(after.IsSuccess);
        Assert.False(after.Value.RemoveOldEditors);
        Assert.False(File.Exists(store.TempPath));
    }

    [Fact]
    public async Task WriteAsync_KeepsTheFileValid_WhenManyWritesRunAtOnce()
    {
        // Arrange
        JsonFileStore<UserPreferencesDocument> store = CreateStore();

        // Act
        OperationResult[] results = await Task.WhenAll(Enumerable.Range(1, 20).Select(hours =>
            store.WriteAsync(new UserPreferencesDocument { PollInterval = TimeSpan.FromHours(hours) }, Token)));
        OperationResult<UserPreferencesDocument> read = await store.ReadAsync(Token);

        // Assert
        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.True(read.IsSuccess);
        Assert.NotNull(read.Value.PollInterval);
        Assert.False(File.Exists(store.BackupPath));
    }

    private JsonFileStore<UserPreferencesDocument> CreateStore()
    {
        return new JsonFileStore<UserPreferencesDocument>(
            _folder.File("test.json"),
            PersistenceJsonContext.Default.UserPreferencesDocument,
            NullLogger.Instance);
    }
}
