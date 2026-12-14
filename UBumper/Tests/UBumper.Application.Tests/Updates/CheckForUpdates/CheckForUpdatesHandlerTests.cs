using Moq;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Application.Releases;
using UBumper.Application.Tests.TestSupport;
using UBumper.Application.Updates.CheckForUpdates;
using UBumper.Domain.Editors;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Results;
using UBumper.Domain.Updates;
using UBumper.Domain.Versions;
using static UBumper.Application.Tests.TestSupport.TestData;

namespace UBumper.Application.Tests.Updates.CheckForUpdates;

public sealed class CheckForUpdatesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IProjectRegistry> _registry = new(MockBehavior.Strict);
    private readonly Mock<IEditorCatalog> _catalog = new(MockBehavior.Strict);
    private readonly Mock<IPreferencesStore> _preferences = new();
    private readonly Mock<IUpdateStateStore> _state = new();
    private readonly FakeTimeProvider _time = new(Now);

    public CheckForUpdatesHandlerTests()
    {
        GivenPreferences(UserPreferences.Default with { NotifyAboutMinorReleases = false });
        GivenState(UpdateState.Empty);
        _catalog
            .Setup(catalog => catalog.GetReleaseInfoAsync(It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EditorVersion version, CancellationToken _) => OperationResult<ReleaseInfo>.Success(Info(version)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_ReturnsOneUpdatePerLineWithOnlyTheProjectsBehind_WhenSeveralLinesHaveNewerPatches()
    {
        // Arrange
        GivenProjects(
            Project("Shooter", "6000.3.27f2"),
            Project("Puzzle", "2022.3.21f1"),
            Project("Racer", "2022.3.62f3"));
        GivenUpgrades(
            Upgrade("2022.3.21f1", "2022.3.62f3"),
            Upgrade("2022.3.62f3", null),
            Upgrade("6000.3.27f2", "6000.3.30f1"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value.Updates,
            update =>
            {
                Assert.Equal(new ReleaseLine(2022, 3), update.Line);
                Assert.Equal(V("2022.3.62f3"), update.Target);
                Assert.Equal(V("2022.3.62f3"), update.Release.Version);
                Assert.Equal(["Puzzle"], update.Projects.Select(project => project.Title));
                Assert.True(update.IsTargetInstalled);
            },
            update =>
            {
                Assert.Equal(new ReleaseLine(6000, 3), update.Line);
                Assert.Equal(V("6000.3.30f1"), update.Target);
                Assert.Equal(["Shooter"], update.Projects.Select(project => project.Title));
                Assert.False(update.IsTargetInstalled);
            });
        Assert.Empty(result.Value.Problems);
        Assert.Empty(result.Value.MinorReleases);
        _catalog.Verify(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNoUpdates_WhenEveryProjectIsOnTheNewestPatch()
    {
        // Arrange
        GivenProjects(Project("Racer", "2022.3.62f3"));
        GivenUpgrades(Upgrade("2022.3.21f1", "2022.3.62f3"), Upgrade("2022.3.62f3", null));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        Assert.Empty(result.Value.Problems);
        _catalog.Verify(catalog => catalog.GetReleaseInfoAsync(It.IsAny<EditorVersion>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_TakesTheTargetFromTheReleaseList_WhenTheProjectsLineIsNotInstalled()
    {
        // Arrange
        GivenProjects(Project("Legacy", "2021.3.10f1"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        GivenReleasePages(
            ["6000.3.30f1", "2021.3.44f1"],
            ["2021.3.45f2", "2021.3.10f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        PatchUpdate update = Assert.Single(result.Value.Updates);
        Assert.Equal(V("2021.3.45f2"), update.Target);
        Assert.False(update.IsTargetInstalled);
        Assert.Equal(["Legacy"], update.Projects.Select(project => project.Title));
        _catalog.Verify(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task HandleAsync_NeverOffersAnAlphaOrBeta_WhenTheyAreNewerThanTheNewestFinal()
    {
        // Arrange: only a beta of 6000.5 is installed, so the dry run has no final for the line.
        GivenProjects(Project("Prototype", "6000.5.0f1"));
        GivenUpgrades(Upgrade("6000.5.0b3", "6000.5.0b9"));
        GivenReleasePages(["6000.5.2a1", "6000.5.1b4", "6000.5.1f1", "6000.5.0f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        PatchUpdate update = Assert.Single(result.Value.Updates);
        Assert.Equal(V("6000.5.1f1"), update.Target);
    }

    [Fact]
    public async Task HandleAsync_ReportsAProblem_WhenTheReleaseListHasNoFinalOfAnUninstalledLine()
    {
        // Arrange
        GivenProjects(Project("Ancient", "5.6.7f1"));
        GivenUpgrades();
        GivenReleasePages(["6000.3.30f1", "2022.3.62f3"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        UpdateCheckProblem problem = Assert.Single(result.Value.Problems);
        Assert.Equal(new ReleaseLine(5, 6), problem.Line);
        Assert.Equal(ErrorKind.NotFound, problem.Error.Kind);
        Assert.Contains("5.6", problem.Error.Message, StringComparison.Ordinal);
        Assert.Equal(["Ancient"], problem.Projects.Select(project => project.Title));
    }

    [Fact]
    public async Task HandleAsync_ReportsAProblemForTheUninstalledLineOnly_WhenTheReleaseListCannotBeRead()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"), Project("Legacy", "2021.3.10f1"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleasePage>.Failure(ErrorKind.NetworkUnavailable, "offline", "NETWORK"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("6000.3.30f1"), Assert.Single(result.Value.Updates).Target);
        UpdateCheckProblem problem = Assert.Single(result.Value.Problems);
        Assert.Equal(new ReleaseLine(2021, 3), problem.Line);
        Assert.Equal(ErrorKind.NetworkUnavailable, problem.Error.Kind);
        Assert.Equal("NETWORK", problem.Error.Code);
        Assert.Contains("offline", problem.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LeavesOutTheTarget_WhenTheUserSkippedIt()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"), Project("Puzzle", "2022.3.21f1"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"), Upgrade("2022.3.21f1", "2022.3.62f3"));
        GivenState(UpdateState.Empty.WithSkipped(V("6000.3.30f1")));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("2022.3.62f3"), Assert.Single(result.Value.Updates).Target);
        Assert.Empty(result.Value.Problems);
    }

    [Fact]
    public async Task HandleAsync_ListsAPinnedProjectApartAndDoesNotOfferItTheUpdate_WhenItIsPinned()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"), Project("Kiosk", "6000.3.25f1"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        GivenState(UpdateState.Empty.WithPinned("C:/Projects/Kiosk", true));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        PatchUpdate update = Assert.Single(result.Value.Updates);
        Assert.Equal(["Shooter"], update.Projects.Select(project => project.Title));
        Assert.Equal(["Kiosk"], update.PinnedProjects.Select(project => project.Title));
    }

    [Fact]
    public async Task HandleAsync_OffersNothing_WhenEveryProjectBehindIsPinned()
    {
        // Arrange
        GivenProjects(Project("Kiosk", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        GivenState(UpdateState.Empty.WithPinned("C:/Projects/Kiosk", true));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
    }

    [Fact]
    public async Task HandleAsync_OffersTheNewerPatch_WhenAnOlderPatchOfTheLineWasSkipped()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.31f1"));
        GivenState(UpdateState.Empty.WithSkipped(V("6000.3.30f1")));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("6000.3.31f1"), Assert.Single(result.Value.Updates).Target);
    }

    [Fact]
    public async Task HandleAsync_LeavesOutTheTarget_WhenItIsSnoozedBeyondNow()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        GivenState(UpdateState.Empty.WithSnooze(V("6000.3.30f1"), Now.AddMinutes(1), Now));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-5)]
    [InlineData(0)]
    public async Task HandleAsync_LeavesOutTheLineAndKeepsTheSnooze_WhenNoProjectWasOpenedSinceItWasMade(int? minutesAfterSnooze)
    {
        // Arrange: a newer patch than the snoozed one has come out, and it stays hidden too.
        DateTimeOffset? lastModified = minutesAfterSnooze is int minutes ? Now.AddMinutes(minutes) : null;
        GivenProjects(Project("Shooter", "6000.3.27f2", lastModified), Project("Other", "2022.3.62f3", Now.AddHours(1)));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.31f1"), Upgrade("2022.3.62f3", null));
        GivenState(UpdateState.Empty.WithSnoozeUntilOpened(V("6000.3.30f1"), Now));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        _state.Verify(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_OffersTheTargetAndRemovesTheSnooze_WhenAProjectOnTheLineWasOpenedSince()
    {
        // Arrange: the project opened is up to date; another on the line is the one behind.
        GivenProjects(
            Project("Shooter", "6000.3.27f2", Now.AddDays(-3)),
            Project("Racer", "6000.3.30f1", Now.AddMinutes(1)));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"), Upgrade("6000.3.30f1", null));
        GivenState(UpdateState.Empty.WithSnoozeUntilOpened(V("6000.3.30f1"), Now));
        _state
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Success());

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("6000.3.30f1"), Assert.Single(result.Value.Updates).Target);
        _state.Verify(
            store => store.SaveAsync(It.Is<UpdateState>(state => state.SnoozesUntilOpened.Count == 0), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_KeepsWhatChangedMeanwhile_WhenRemovingAnEndedSnooze()
    {
        // Arrange: the user pins a project while the projects are being listed.
        UpdateState atStart = UpdateState.Empty.WithSnoozeUntilOpened(V("6000.3.30f1"), Now);
        _state
            .SetupSequence(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(atStart))
            .ReturnsAsync(OperationResult<UpdateState>.Success(atStart.WithPinned("C:/Projects/Kiosk", true)));
        _state
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Success());
        GivenProjects(Project("Shooter", "6000.3.27f2", Now.AddMinutes(1)));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        _state.Verify(
            store => store.SaveAsync(
                It.Is<UpdateState>(state => state.SnoozesUntilOpened.Count == 0 && state.IsPinned("C:/Projects/Kiosk")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheEndedSnoozeCannotBeRemoved()
    {
        // Arrange
        GivenState(UpdateState.Empty.WithSnoozeUntilOpened(V("6000.3.30f1"), Now));
        _state
            .Setup(store => store.SaveAsync(It.IsAny<UpdateState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult.Failure(ErrorKind.Failed, "disk full"));
        GivenProjects(Project("Shooter", "6000.3.27f2", Now.AddMinutes(1)));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk full", result.Error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-90)]
    public async Task HandleAsync_OffersTheTarget_WhenItsSnoozeHasExpired(int minutesFromNow)
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        GivenState(UpdateState.Empty.WithSnooze(V("6000.3.30f1"), Now.AddMinutes(minutesFromNow), Now.AddDays(-1)));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(V("6000.3.30f1"), Assert.Single(result.Value.Updates).Target);
    }

    [Fact]
    public async Task HandleAsync_ListsPreReleaseProjectsWithoutOffers_WhenProjectsAreOnAlphaOrBeta()
    {
        // Arrange
        GivenProjects(Project("Beta", "6000.5.0b3"), Project("Alpha", "7000.0.0a23"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        Assert.Empty(result.Value.Problems);
        Assert.Equal(["Beta", "Alpha"], result.Value.PreReleaseProjects.Select(project => project.Title));
        _catalog.Verify(catalog => catalog.GetAvailableUpgradesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_TracksOnlyTheFinalProjects_WhenALineHasBothBetaAndFinalProjects()
    {
        // Arrange
        GivenProjects(Project("Released", "6000.3.27f2"), Project("Experiment", "6000.3.0b2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(["Released"], Assert.Single(result.Value.Updates).Projects.Select(project => project.Title));
        Assert.Equal(["Experiment"], result.Value.PreReleaseProjects.Select(project => project.Title));
    }

    [Fact]
    public async Task HandleAsync_ReturnsAnEmptyResultWithoutCallingTheCli_WhenNoProjectsAreRegistered()
    {
        // Arrange
        GivenProjects();
        GivenPreferences(UserPreferences.Default);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        Assert.Empty(result.Value.MinorReleases);
        Assert.Empty(result.Value.Problems);
        Assert.Empty(result.Value.PreReleaseProjects);
        _catalog.Verify(catalog => catalog.GetAvailableUpgradesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _catalog.Verify(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheProjectListCannotBeRead()
    {
        // Arrange
        _registry
            .Setup(registry => registry.GetProjectsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<UnityProject>>.Failure(ErrorKind.CliNotFound, "unity not found"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.CliNotFound, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheDryRunUpgradeListCannotBeRead()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        _catalog
            .Setup(catalog => catalog.GetAvailableUpgradesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<PatchUpgrade>>.Failure(ErrorKind.Timeout, "timed out"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Timeout, result.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenTheUpdateStateCannotBeLoaded()
    {
        // Arrange
        _state
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Failure(ErrorKind.Failed, "disk error"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk error", result.Error.Message);
    }

    [Fact]
    public async Task HandleAsync_Fails_WhenThePreferencesCannotBeLoaded()
    {
        // Arrange
        _preferences
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Failure(ErrorKind.Failed, "disk error"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("disk error", result.Error.Message);
    }

    [Fact]
    public async Task HandleAsync_ReportsAProblem_WhenTheTargetsReleaseDetailsCannotBeRead()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        _catalog
            .Setup(catalog => catalog.GetReleaseInfoAsync(V("6000.3.30f1"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleaseInfo>.Failure(ErrorKind.NotFound, "no such release", "RELEASE_NOT_FOUND"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Updates);
        UpdateCheckProblem problem = Assert.Single(result.Value.Problems);
        Assert.Equal(new ReleaseLine(6000, 3), problem.Line);
        Assert.Equal("RELEASE_NOT_FOUND", problem.Error.Code);
        Assert.Contains("6000.3.30f1", problem.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_AnnouncesTheNewestFinalMinorPerMajor_WhenMinorNoticesAreOn()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenProjects(
            Project("Shooter", "6000.3.30f1"),
            Project("Racer", "6000.4.1f1"),
            Project("Puzzle", "2022.3.62f3"));
        GivenUpgrades(Upgrade("6000.3.30f1", null), Upgrade("6000.4.1f1", null), Upgrade("2022.3.62f3", null));
        GivenReleasePages(["7000.0.0a23", "6000.8.0b3", "6000.7.1f1", "6000.6.12f1", "6000.7.0f1", "2022.3.62f3", "6000.4.1f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        MinorReleaseNotice notice = Assert.Single(result.Value.MinorReleases);
        Assert.Equal(new ReleaseLine(6000, 7), notice.Line);
        Assert.Equal(V("6000.7.1f1"), notice.Version);
        Assert.Equal(new ReleaseLine(6000, 4), notice.NewestLineInUse);
        Assert.Empty(result.Value.Updates);
        Assert.Empty(result.Value.Problems);
    }

    [Fact]
    public async Task HandleAsync_LeavesOutTheMinorNotice_WhenThatLineWasAlreadyNotified()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenState(UpdateState.Empty.WithNotifiedMinorRelease(new ReleaseLine(6000, 7)));
        GivenProjects(Project("Shooter", "6000.3.30f1"));
        GivenUpgrades(Upgrade("6000.3.30f1", null));
        GivenReleasePages(["6000.7.1f1", "6000.6.12f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.MinorReleases);
    }

    [Fact]
    public async Task HandleAsync_AnnouncesAnEvenNewerMinor_WhenAnOlderNewMinorWasAlreadyNotified()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenState(UpdateState.Empty.WithNotifiedMinorRelease(new ReleaseLine(6000, 7)));
        GivenProjects(Project("Shooter", "6000.3.30f1"));
        GivenUpgrades(Upgrade("6000.3.30f1", null));
        GivenReleasePages(["6000.8.0f1", "6000.7.1f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new ReleaseLine(6000, 8), Assert.Single(result.Value.MinorReleases).Line);
    }

    [Fact]
    public async Task HandleAsync_IgnoresPreReleaseProjects_WhenWorkingOutTheMinorsInUse()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenProjects(Project("Shooter", "6000.4.1f1"), Project("Beta", "6000.8.0b3"));
        GivenUpgrades(Upgrade("6000.4.1f1", null));
        GivenReleasePages(["6000.8.0b3", "6000.7.1f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        MinorReleaseNotice notice = Assert.Single(result.Value.MinorReleases);
        Assert.Equal(V("6000.7.1f1"), notice.Version);
        Assert.Equal(["Beta"], result.Value.PreReleaseProjects.Select(project => project.Title));
    }

    [Fact]
    public async Task HandleAsync_AnnouncesNothingAndSkipsTheReleaseList_WhenMinorNoticesAreOff()
    {
        // Arrange
        GivenProjects(Project("Shooter", "6000.3.30f1"));
        GivenUpgrades(Upgrade("6000.3.30f1", null));
        GivenReleasePages(["6000.7.1f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.MinorReleases);
        _catalog.Verify(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ReportsAMinorReleaseProblem_WhenTheReleaseListCannotBeReadForMinorNotices()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenProjects(Project("Shooter", "6000.3.27f2"));
        GivenUpgrades(Upgrade("6000.3.27f2", "6000.3.30f1"));
        _catalog
            .Setup(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<ReleasePage>.Failure(ErrorKind.NetworkUnavailable, "offline"));

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Updates);
        UpdateCheckProblem problem = Assert.Single(result.Value.Problems);
        Assert.Null(problem.Line);
        Assert.Empty(problem.Projects);
        Assert.Equal(ErrorKind.NetworkUnavailable, problem.Error.Kind);
    }

    [Fact]
    public async Task HandleAsync_ReadsTheReleaseListOnce_WhenSeveralLinesAndMinorNoticesNeedIt()
    {
        // Arrange
        GivenPreferences(UserPreferences.Default);
        GivenProjects(Project("Legacy", "2021.3.10f1"), Project("Old", "2020.3.1f1"));
        GivenUpgrades();
        GivenReleasePages(["2021.3.45f2", "2020.3.48f1"]);

        // Act
        OperationResult<CheckForUpdatesResponse> result = await CreateHandler().HandleAsync(new CheckForUpdatesRequest(), Token);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal([V("2020.3.48f1"), V("2021.3.45f2")], result.Value.Updates.Select(update => update.Target));
        _catalog.Verify(catalog => catalog.GetReleasesAsync(It.IsAny<ReleaseQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private CheckForUpdatesHandler CreateHandler()
    {
        return new CheckForUpdatesHandler(
            new CheckForUpdatesValidator(),
            _registry.Object,
            _catalog.Object,
            new ReleaseListReader(_catalog.Object),
            _preferences.Object,
            _state.Object,
            _time);
    }

    private void GivenPreferences(UserPreferences preferences)
    {
        _preferences
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UserPreferences>.Success(preferences));
    }

    private void GivenState(UpdateState state)
    {
        _state
            .Setup(store => store.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<UpdateState>.Success(state));
    }

    private void GivenProjects(params UnityProject[] projects)
    {
        _registry
            .Setup(registry => registry.GetProjectsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<UnityProject>>.Success(projects));
    }

    private void GivenUpgrades(params PatchUpgrade[] upgrades)
    {
        _catalog
            .Setup(catalog => catalog.GetAvailableUpgradesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<IReadOnlyList<PatchUpgrade>>.Success(upgrades));
    }

    private void GivenReleasePages(params string[][] pages)
    {
        for (int index = 0; index < pages.Length; index++)
        {
            int offset = index * ReleaseListReader.PageSize;
            int? next = index + 1 < pages.Length ? offset + ReleaseListReader.PageSize : null;
            ReleasePage page = new(pages[index].Select(Release).ToList(), next);
            _catalog
                .Setup(catalog => catalog.GetReleasesAsync(It.Is<ReleaseQuery>(query => query.Offset == offset), It.IsAny<CancellationToken>()))
                .ReturnsAsync(OperationResult<ReleasePage>.Success(page));
        }
    }
}
