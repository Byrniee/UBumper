using Microsoft.Extensions.Logging;
using Moq;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Persistence.Files;
using UBumper.Persistence.Preferences;
using UBumper.Persistence.Tests.TestSupport;

namespace UBumper.Persistence.Tests.Preferences;

public sealed class JsonPreferencesStoreTests : IDisposable
{
    private readonly TempDirectory _folder = new();
    private readonly Mock<ILogger<JsonPreferencesStore>> _logger = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string FilePath => _folder.File(JsonPreferencesStore.FileName);

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public async Task LoadAsync_ReturnsWhatWasSaved_WhenSettingsWereSaved()
    {
        // Arrange
        UserPreferences saved = new(TimeSpan.FromHours(12), false, UpgradeMode.Full, true, false);
        await CreateStore().SaveAsync(saved, Token);

        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(saved, result.Value);
    }

    [Fact]
    public async Task SaveAsync_CreatesTheFolder_WhenItDoesNotExistYet()
    {
        // Arrange
        string nested = Path.Combine(_folder.Path, "deeper", "still");
        JsonPreferencesStore store = new(new AppDataDirectory(nested), _logger.Object);

        // Act
        OperationResult result = await store.SaveAsync(UserPreferences.Default, Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(File.Exists(Path.Combine(nested, JsonPreferencesStore.FileName)));
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheDefaults_WhenTheFileIsMissing()
    {
        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UserPreferences.Default, result.Value);
        Assert.False(File.Exists(FilePath));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{ \"pollInterval\": \"soon\" }")]
    [InlineData("")]
    public async Task LoadAsync_ReturnsTheDefaultsAndKeepsTheFileAsBak_WhenTheFileIsCorrupt(string content)
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, content, Token);

        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UserPreferences.Default, result.Value);
        Assert.False(File.Exists(FilePath));
        Assert.Equal(content, await File.ReadAllTextAsync(FilePath + ".bak", Token));
        _logger.VerifyLogged(LogLevel.Warning, Times.Once());
    }

    [Fact]
    public async Task LoadAsync_UsesTheDefaultForEachBadField_WhenFieldsAreMissingOrOutOfRange()
    {
        // Arrange
        await File.WriteAllTextAsync(
            FilePath,
            """{ "pollInterval": "00:10:00", "defaultUpgradeMode": "Sideways", "startAtLogin": true, "futureSetting": 1 }""",
            Token);

        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UserPreferences.Default with { StartAtLogin = true }, result.Value);
        Assert.False(File.Exists(FilePath + ".bak"));
    }

    [Fact]
    public async Task SaveAsync_WritesReadableJson_WhenSettingsAreSaved()
    {
        // Arrange
        UserPreferences saved = UserPreferences.Default with { DefaultUpgradeMode = UpgradeMode.Full };

        // Act
        await CreateStore().SaveAsync(saved, Token);

        // Assert
        string json = await File.ReadAllTextAsync(FilePath, Token);
        Assert.Contains("\"defaultUpgradeMode\": \"Full\"", json, StringComparison.Ordinal);
        Assert.Contains("\"pollInterval\": \"06:00:00\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheSavedThemeAndAccent_WhenTheyWereSaved()
    {
        // Arrange
        UserPreferences saved = UserPreferences.Default with { Theme = AppTheme.Dark, AccentColour = "#4F46E5" };
        await CreateStore().SaveAsync(saved, Token);

        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(AppTheme.Dark, result.Value.Theme);
        Assert.Equal("#4F46E5", result.Value.AccentColour);
    }

    [Fact]
    public async Task LoadAsync_UsesTheDefaultThemeAndAccent_WhenTheFileHasBadValues()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, """{ "theme": "Purple", "accentColour": "teal" }""", Token);

        // Act
        OperationResult<UserPreferences> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(AppTheme.System, result.Value.Theme);
        Assert.Equal(UserPreferences.DefaultAccentColour, result.Value.AccentColour);
    }

    private JsonPreferencesStore CreateStore()
    {
        return new JsonPreferencesStore(_folder.AppData, _logger.Object);
    }
}
