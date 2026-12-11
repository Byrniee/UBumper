using UBumper.Desktop.Mapping;
using UBumper.Desktop.Notifications;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.Mapping;

public sealed class PatchUpdateMappingTests
{
    [Fact]
    public void MapToPatchNotification_FillsTheText_WhenOneProjectIsBehind()
    {
        // Act
        PatchNotification notification = Update("6000.3.30f1", "Alpha").MapToPatchNotification();

        // Assert
        Assert.Equal("Unity 6000.3.30f1 is out", notification.Title);
        Assert.Equal("6000.3 line", notification.LineText);
        Assert.Equal("1 project is on an older 6000.3 patch", notification.ProjectCountText);
        Assert.Equal("Alpha", notification.ProjectNames);
        Assert.Equal("Released 9 Dec 2026", notification.ReleaseDateText);
        Assert.Equal("Unity 6000.3.30f1: 1 project", notification.MenuHeader);
    }

    [Fact]
    public void MapToPatchNotification_ListsThreeNamesThenMore_WhenFiveProjectsAreBehind()
    {
        // Act
        PatchNotification notification = Update("6000.3.30f1", "A", "B", "C", "D", "E").MapToPatchNotification();

        // Assert
        Assert.Equal("5 projects are on an older 6000.3 patch", notification.ProjectCountText);
        Assert.Equal("A, B, C, +2 more", notification.ProjectNames);
    }

    [Fact]
    public void MapToPatchNotification_LeavesOutTheDate_WhenTheReleaseDateIsUnknown()
    {
        // Arrange
        Abstractions.Updates.CheckForUpdates.PatchUpdate update = Update("6000.3.30f1", "Alpha");
        update = update with { Release = update.Release with { ReleaseDate = null } };

        // Act
        PatchNotification notification = update.MapToPatchNotification();

        // Assert
        Assert.Null(notification.ReleaseDateText);
    }
}
