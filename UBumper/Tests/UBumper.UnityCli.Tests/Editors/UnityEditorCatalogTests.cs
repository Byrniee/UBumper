using UBumper.Domain.Editors;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Editors;
using UBumper.UnityCli.Tests.TestSupport;

namespace UBumper.UnityCli.Tests.Editors;

public sealed class UnityEditorCatalogTests
{
    [Fact]
    public async Task GetInstalledEditorsAsync_MapsEveryEditor_WhenTheCliListsThem()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-installed.json");
        UnityEditorCatalog catalog = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<InstalledEditor>> result = await catalog.GetInstalledEditorsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["editors", "--installed"], cli.Arguments);
        Assert.Equal(7, result.Value.Count);
        InstalledEditor first = result.Value[1];
        Assert.Equal(EditorVersion.Parse("6000.3.27f2"), first.Version);
        Assert.Equal("x86_64", first.Architecture);
        Assert.Equal(@"C:\Program Files\Unity\Hub\Editor\6000.3.27f2\Editor\Unity.exe", first.ExecutablePath);
        Assert.Equal(["Web", "Windows"], first.ModuleNames);
        Assert.False(first.IsDefault);
        Assert.Empty(result.Value[6].ModuleNames);
    }

    [Fact]
    public async Task GetAvailableUpgradesAsync_MapsTargetsAndNullTargets_WhenTheDryRunSucceeds()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-upgrade-dry-run.json");
        UnityEditorCatalog catalog = new(cli.Client);

        // Act
        OperationResult<IReadOnlyList<PatchUpgrade>> result = await catalog.GetAvailableUpgradesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["editors", "upgrade", "--all", "--dry-run"], cli.Arguments);
        Assert.Equal(7, result.Value.Count);

        PatchUpgrade line6000_3 = Assert.Single(result.Value, upgrade => upgrade.Current == EditorVersion.Parse("6000.3.27f2"));
        Assert.Equal(EditorVersion.Parse("6000.3.30f1"), line6000_3.Target);
        Assert.True(line6000_3.IsAvailable);

        PatchUpgrade latest = Assert.Single(result.Value, upgrade => upgrade.Current == EditorVersion.Parse("6000.7.0f1"));
        Assert.Null(latest.Target);
        Assert.False(latest.IsAvailable);
    }

    [Fact]
    public async Task GetReleaseInfoAsync_ReturnsTheChangesetAndDetails_WhenTheReleaseExists()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-info.json");
        UnityEditorCatalog catalog = new(cli.Client);

        // Act
        OperationResult<ReleaseInfo> result = await catalog.GetReleaseInfoAsync(EditorVersion.Parse("6000.3.30f1"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["editors", "info", "6000.3.30f1"], cli.Arguments);
        Assert.Equal(EditorVersion.Parse("6000.3.30f1"), result.Value.Version);
        Assert.Equal("2fdaaa454674", result.Value.Changeset);
        Assert.Equal("LTS", result.Value.Stream);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 10, 36, 13, 752, TimeSpan.Zero), result.Value.ReleaseDate);
        Assert.NotNull(result.Value.ReleaseNotesUrl);
        Assert.EndsWith(".md", result.Value.ReleaseNotesUrl.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetReleaseInfoAsync_ReturnsNotFound_WhenTheReleaseDoesNotExist()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("editors-info-not-found.json", exitCode: 11);
        UnityEditorCatalog catalog = new(cli.Client);

        // Act
        OperationResult<ReleaseInfo> result = await catalog.GetReleaseInfoAsync(EditorVersion.Parse("9999.9.9f9"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }

    [Fact]
    public async Task GetReleasesAsync_MapsThePageAndNextOffset_WhenThereAreMoreReleases()
    {
        // Arrange
        FakeCli cli = FakeCli.FromFixture("releases.json");
        UnityEditorCatalog catalog = new(cli.Client);

        // Act
        OperationResult<ReleasePage> result = await catalog.GetReleasesAsync(new ReleaseQuery(Limit: 5, Offset: 0, FromYear: 2025), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["releases", "--limit", "5", "--offset", "0", "--from-year", "2025"], cli.Arguments);
        Assert.Equal(5, result.Value.Items.Count);
        Assert.Equal(5, result.Value.NextOffset);

        ReleaseSummary installed = Assert.Single(result.Value.Items, release => release.IsInstalled);
        Assert.Equal(EditorVersion.Parse("6000.7.0f1"), installed.Version);
        Assert.True(installed.IsLts);

        ReleaseSummary alpha = Assert.Single(result.Value.Items, release => release.Version.Stream == ReleaseStream.Alpha);
        Assert.Equal("ALPHA", alpha.Stream);
        Assert.False(alpha.IsLts);
    }
}
