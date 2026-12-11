using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Mapping;
using UBumper.Desktop.Notifications;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.Mapping;

public sealed class PatchUpdateMappingTests
{
    [Fact]
    public void MapToPatchNotification_SaysTheVersionIsAvailableAndHowManyProjectsUseTheLine_WhenSeveralProjectsAreBehind()
    {
        // Arrange
        PatchUpdate update = Update("6000.3.30f1", "Alpha", "Beta", "Gamma", "Delta");

        // Act
        PatchNotification notification = update.MapToPatchNotification();

        // Assert
        Assert.Equal("Unity 6000.3.30f1 is available", notification.Title);
        Assert.Equal("4 of your projects use 6000.3", notification.ProjectCountText);
        Assert.Equal("Unity 6000.3.30f1: 4 projects", notification.MenuHeader);
        Assert.Equal(new Uri("https://unity.com/releases/editor/whats-new/6000.3.30f1"), notification.ReleaseNotes);
    }

    [Fact]
    public void MapToPatchNotification_UsesTheSingular_WhenOneProjectIsBehind()
    {
        // Arrange
        PatchUpdate update = Update("6000.3.30f1", "Alpha");

        // Act
        PatchNotification notification = update.MapToPatchNotification();

        // Assert
        Assert.Equal("1 of your projects uses 6000.3", notification.ProjectCountText);
        Assert.Equal("Unity 6000.3.30f1: 1 project", notification.MenuHeader);
    }
}
