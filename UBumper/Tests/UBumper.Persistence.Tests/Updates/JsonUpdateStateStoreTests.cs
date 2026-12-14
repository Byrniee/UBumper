using Microsoft.Extensions.Logging;
using Moq;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;
using UBumper.Persistence.Tests.TestSupport;
using UBumper.Persistence.Updates;

namespace UBumper.Persistence.Tests.Updates;

public sealed class JsonUpdateStateStoreTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly TempDirectory _folder = new();
    private readonly Mock<ILogger<JsonUpdateStateStore>> _logger = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string FilePath => _folder.File(JsonUpdateStateStore.FileName);

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public async Task LoadAsync_ReturnsWhatWasSaved_WhenStateWasSaved()
    {
        // Arrange
        UpdateState saved = UpdateState.Empty
            .WithSkipped(EditorVersion.Parse("2022.3.62f2"))
            .WithSnooze(EditorVersion.Parse("6000.3.30f1"), new DateTimeOffset(2026, 12, 10, 19, 0, 0, TimeSpan.FromHours(1)), Now)
            .WithNotifiedMinorRelease(new ReleaseLine(6000, 7))
            .WithNotifiedAppRelease(new AppVersion(1, 1, 0))
            .WithPinned("/projects/alpha", true);
        await CreateStore().SaveAsync(saved, Token);

        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([EditorVersion.Parse("2022.3.62f2")], result.Value.SkippedVersions);
        KeyValuePair<EditorVersion, DateTimeOffset> snooze = Assert.Single(result.Value.Snoozes);
        Assert.Equal(EditorVersion.Parse("6000.3.30f1"), snooze.Key);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero), snooze.Value);
        Assert.Equal([new ReleaseLine(6000, 7)], result.Value.NotifiedMinorReleases);
        Assert.Equal(new AppVersion(1, 1, 0), result.Value.NotifiedAppRelease);
    }

    [Fact]
    public async Task LoadAsync_ReturnsAnEmptyState_WhenTheFileIsMissing()
    {
        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.SkippedVersions);
        Assert.Empty(result.Value.Snoozes);
        Assert.Empty(result.Value.NotifiedMinorReleases);
    }

    [Fact]
    public async Task LoadAsync_ReturnsAnEmptyStateAndKeepsTheFileAsBak_WhenTheFileIsCorrupt()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "{ \"skippedVersions\": [", Token);

        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.SkippedVersions);
        Assert.True(File.Exists(FilePath + ".bak"));
        Assert.False(File.Exists(FilePath));
        _logger.VerifyLogged(LogLevel.Warning, Times.Once());
    }

    [Fact]
    public async Task LoadAsync_DropsOnlyTheBadEntries_WhenSomeEntriesCannotBeParsed()
    {
        // Arrange
        await File.WriteAllTextAsync(
            FilePath,
            """
            {
              "skippedVersions": ["6000.3.30f1", "2022.3.62f1c1", "nonsense"],
              "snoozes": [
                { "version": "6000.4.1f1", "until": "2026-12-11T09:00:00+00:00" },
                { "version": "bad", "until": "2026-12-11T09:00:00+00:00" },
                { "version": "6000.5.1f1" }
              ],
              "notifiedMinorReleases": ["6000.7", "six"]
            }
            """,
            Token);

        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([EditorVersion.Parse("6000.3.30f1")], result.Value.SkippedVersions);
        Assert.Equal([EditorVersion.Parse("6000.4.1f1")], result.Value.Snoozes.Keys);
        Assert.Equal([new ReleaseLine(6000, 7)], result.Value.NotifiedMinorReleases);
        Assert.False(File.Exists(FilePath + ".bak"));
    }

    [Fact]
    public async Task LoadAsync_ReturnsThePinnedProjects_WhenProjectsWerePinned()
    {
        // Arrange
        UpdateState saved = UpdateState.Empty.WithPinned("C:/Projects/Racer", true).WithPinned("/home/me/Kiosk", true);
        await CreateStore().SaveAsync(saved, Token);

        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["/home/me/Kiosk", "C:/Projects/Racer"], result.Value.PinnedProjects.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task LoadAsync_ReturnsTheSnoozesUntilOpened_WhenTheyWereSaved()
    {
        // Arrange
        EditorVersion version = EditorVersion.Parse("6000.3.30f1");
        await CreateStore().SaveAsync(UpdateState.Empty.WithSnoozeUntilOpened(version, Now), Token);

        // Act
        OperationResult<UpdateState> result = await CreateStore().LoadAsync(Token);

        // Assert
        Assert.True(result.IsSuccess);
        KeyValuePair<EditorVersion, DateTimeOffset> snooze = Assert.Single(result.Value.SnoozesUntilOpened);
        Assert.Equal(version, snooze.Key);
        Assert.Equal(Now, snooze.Value);
        Assert.Empty(result.Value.Snoozes);
    }

    private JsonUpdateStateStore CreateStore()
    {
        return new JsonUpdateStateStore(_folder.AppData, _logger.Object);
    }
}
