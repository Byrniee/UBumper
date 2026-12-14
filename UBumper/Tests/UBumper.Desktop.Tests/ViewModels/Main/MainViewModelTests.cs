using Moq;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels.Main;
using UBumper.Desktop.ViewModels.UpdateFlow;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels.Main;

public sealed class MainViewModelTests
{
    private static readonly DateTimeOffset FirstCheck = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SecondCheck = FirstCheck.AddHours(6);

    private readonly UpdateFlowMocks _flow = new();
    private readonly DesktopMocks _desktop = new();

    [Fact]
    public void Refresh_AddsALinePerUpdateAndOpensTheFirst_WhenACheckFinishes()
    {
        // Arrange
        MainViewModel main = Create();

        // Act
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")));

        // Assert
        Assert.Equal(["6000.3.30f1", "2022.3.62f3"], main.Lines.Select(line => line.Update.Target.ToString()));
        Assert.Same(main.Lines[0], main.SelectedLine);
        Assert.Same(main.Lines[0], main.CurrentPage);
        Assert.False(main.IsEmpty);
    }

    [Fact]
    public void Refresh_ShowsTheEmptyState_WhenThereIsNothingToDo()
    {
        // Arrange
        MainViewModel main = Create();

        // Act
        main.Refresh(Snapshot(FirstCheck));

        // Assert
        Assert.True(main.IsEmpty);
        Assert.Null(main.CurrentPage);
        Assert.Equal("Up to date", main.StatusText);
    }

    [Fact]
    public void Refresh_RemovesAnIdleLine_WhenItsUpdateIsGone()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha"), Update("2022.3.62f3", "Beta")));

        // Act
        main.Refresh(Snapshot(SecondCheck, Update("2022.3.62f3", "Beta")));

        // Assert
        UpdateViewModel line = Assert.Single(main.Lines);
        Assert.Equal("2022.3.62f3", line.Update.Target.ToString());
        Assert.Same(line, main.SelectedLine);
    }

    [Fact]
    public void Refresh_ReplacesAnIdleLine_WhenItsProjectsChanged()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha")));
        UpdateViewModel before = main.Lines[0];

        // Act
        main.Refresh(Snapshot(SecondCheck, Update("6000.3.30f1", "Alpha", "Beta")));

        // Assert
        UpdateViewModel after = Assert.Single(main.Lines);
        Assert.NotSame(before, after);
        Assert.Equal(2, after.Update.Projects.Count);
        Assert.Same(after, main.SelectedLine);
    }

    [Fact]
    public void Refresh_KeepsTheSameLine_WhenNothingAboutItChanged()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha")));
        UpdateViewModel before = main.Lines[0];

        // Act
        main.Refresh(Snapshot(SecondCheck, Update("6000.3.30f1", "Alpha")));

        // Assert
        Assert.Same(before, Assert.Single(main.Lines));
    }

    [Fact]
    public async Task Refresh_KeepsAResolvedLineOut_UntilACheckStartedAfterItFinishes()
    {
        // Arrange
        MainViewModel main = Create();
        PatchUpdate update = Update("6000.3.30f1", "Alpha");
        main.Refresh(Snapshot(FirstCheck, update));
        await main.Lines[0].SkipCommand.ExecuteAsync(null);

        // Act
        main.Refresh(Snapshot(FirstCheck, update));
        int afterStaleSnapshot = main.Lines.Count;
        main.Refresh(new UpdatesSnapshot([update], [], "Checking for updates…", true, FirstCheck));
        main.Refresh(Snapshot(SecondCheck, update));

        // Assert
        Assert.Equal(0, afterStaleSnapshot);
        Assert.Single(main.Lines);
    }

    [Fact]
    public void Refresh_ListsMinorReleasesAsNews_WhenTheCheckFindsThem()
    {
        // Arrange
        MainViewModel main = Create();

        // Act
        main.Refresh(Snapshot(FirstCheck, [Minor("6000.5.1f1")]));

        // Assert
        Assert.True(main.HasNews);
        Assert.Same(main.News[0], main.SelectedNews);
        Assert.Same(main.News[0], main.CurrentPage);
    }

    [Fact]
    public void Refresh_DoesNotBringNewsBack_WhenItWasAcknowledged()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, [Minor("6000.5.1f1")]));

        // Act
        main.News[0].AcknowledgeCommand.Execute(null);
        main.Refresh(Snapshot(SecondCheck, [Minor("6000.5.1f1")]));

        // Assert
        Assert.Empty(main.News);
        Assert.True(main.IsEmpty);
    }

    [Fact]
    public void Select_OpensTheRequestedLine_WhenItIsListed()
    {
        // Arrange
        MainViewModel main = Create();
        PatchUpdate second = Update("2022.3.62f3", "Beta");
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha"), second));

        // Act
        main.Select(second.Target);

        // Assert
        Assert.Same(main.Lines[1], main.SelectedLine);
        Assert.Same(main.Lines[1], main.CurrentPage);
    }

    [Fact]
    public void SelectedNews_ClearsTheSelectedLine_WhenNewsIsPicked()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, [Minor("6000.5.1f1")], Update("6000.3.30f1", "Alpha")));

        // Act
        main.SelectedNews = main.News[0];

        // Assert
        Assert.Null(main.SelectedLine);
        Assert.Same(main.News[0], main.CurrentPage);
    }

    [Fact]
    public void CheckNowCommand_StartsACheckAndShowsItIsChecking_WhenClicked()
    {
        // Arrange
        _desktop.Trigger.Setup(trigger => trigger.RequestCheck()).Returns(true);
        MainViewModel main = Create();

        // Act
        main.CheckNowCommand.Execute(null);

        // Assert
        _desktop.Trigger.Verify(trigger => trigger.RequestCheck(), Times.Once);
        Assert.True(main.IsChecking);
        Assert.False(main.CheckNowCommand.CanExecute(null));
    }

    [Fact]
    public void OpenSettingsCommand_OpensSettings_WhenClicked()
    {
        // Arrange
        MainViewModel main = Create();

        // Act
        main.OpenSettingsCommand.Execute(null);

        // Assert
        _desktop.Settings.Verify(settings => settings.Launch(), Times.Once);
    }

    [Fact]
    public void Refresh_ListsTheNewReleaseAndOpensIt_WhenThereIsNothingElse()
    {
        // Arrange
        MainViewModel main = Create();

        // Act
        main.Refresh(Snapshot(FirstCheck) with { AppRelease = AppReleaseData.Release() });

        // Assert
        AppReleaseViewModel release = Assert.Single(main.AppReleases);
        Assert.Same(release, main.CurrentPage);
        Assert.True(main.HasNews);
        Assert.False(main.IsEmpty);
    }

    [Fact]
    public void Refresh_RemovesTheRelease_WhenItIsNoLongerNewer()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck) with { AppRelease = AppReleaseData.Release() });

        // Act
        main.Refresh(Snapshot(SecondCheck));

        // Assert
        Assert.Empty(main.AppReleases);
        Assert.Null(main.CurrentPage);
        Assert.True(main.IsEmpty);
    }

    [Fact]
    public void SelectAppRelease_ShowsItsPage_WhenAnUpdateWasSelected()
    {
        // Arrange
        MainViewModel main = Create();
        main.Refresh(Snapshot(FirstCheck, Update("6000.3.30f1", "Alpha")) with { AppRelease = AppReleaseData.Release() });

        // Act
        main.SelectAppRelease();

        // Assert
        Assert.Same(main.AppReleases[0], main.CurrentPage);
        Assert.Null(main.SelectedLine);
    }

    private static UpdatesSnapshot Snapshot(DateTimeOffset checkedAt, params PatchUpdate[] updates)
    {
        return Snapshot(checkedAt, [], updates);
    }

    private static UpdatesSnapshot Snapshot(DateTimeOffset checkedAt, IReadOnlyList<MinorReleaseNotice> news, params PatchUpdate[] updates)
    {
        return new UpdatesSnapshot(updates, news, updates.Length == 0 && news.Count == 0 ? "Up to date" : "Updates found", false, checkedAt);
    }

    private MainViewModel Create()
    {
        return new MainViewModel(_flow.Factory, _desktop.Factory.CreateMinor, release => new AppReleaseViewModel(release, _desktop.UrlLauncher.Object), _desktop.Trigger.Object, _desktop.Settings.Object);
    }
}
