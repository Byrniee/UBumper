using UBumper.Domain.Updates;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Tests.Updates;

public sealed class UpdateStateTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly EditorVersion Target = EditorVersion.Parse("6000.3.30f1");

    [Fact]
    public void IsSnoozed_IsTrueOnlyBeforeTheSnoozeEnds_WhenAVersionIsSnoozed()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithSnooze(Target, Now.AddHours(1), Now);

        // Act / Assert
        Assert.True(state.IsSnoozed(Target, Now));
        Assert.False(state.IsSnoozed(Target, Now.AddHours(1)));
        Assert.False(state.IsSnoozed(EditorVersion.Parse("6000.3.31f1"), Now));
    }

    [Fact]
    public void IsSnoozed_HidesTheWholeLine_WhenSnoozedUntilAProjectIsOpened()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithSnoozeUntilOpened(Target, Now);

        // Act / Assert
        Assert.True(state.IsSnoozed(Target, Now.AddYears(1)));
        Assert.True(state.IsSnoozed(EditorVersion.Parse("6000.3.31f1"), Now));
        Assert.False(state.IsSnoozed(EditorVersion.Parse("6000.4.1f1"), Now));
    }

    [Fact]
    public void WithSnoozeUntilOpened_ReplacesTheTimedSnooze_WhenTheVersionHadOne()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithSnooze(Target, Now.AddHours(1), Now);

        // Act
        UpdateState changed = state.WithSnoozeUntilOpened(Target, Now);

        // Assert
        Assert.Empty(changed.Snoozes);
        Assert.Equal(Now, changed.SnoozesUntilOpened[Target]);
    }

    [Fact]
    public void WithoutSnoozeAndWithSkipped_EndTheSnoozeUntilOpened_WhenTheVersionHasOne()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithSnoozeUntilOpened(Target, Now);

        // Act / Assert
        Assert.Empty(state.WithoutSnooze(Target).SnoozesUntilOpened);
        Assert.Empty(state.WithSkipped(Target).SnoozesUntilOpened);
        Assert.Empty(state.WithSnooze(Target, Now.AddHours(1), Now).SnoozesUntilOpened);
    }

    [Fact]
    public void WithoutSnoozesUntilOpened_KeepsANewerSnooze_WhenTheVersionWasSnoozedAgain()
    {
        // Arrange
        UpdateState older = UpdateState.Empty.WithSnoozeUntilOpened(Target, Now);
        UpdateState newer = UpdateState.Empty.WithSnoozeUntilOpened(Target, Now.AddHours(1));

        // Act
        UpdateState changed = newer.WithoutSnoozesUntilOpened(older.SnoozesUntilOpened);

        // Assert
        Assert.Equal(Now.AddHours(1), changed.SnoozesUntilOpened[Target]);
    }

    [Fact]
    public void OtherChanges_KeepTheSnoozeUntilOpened_WhenTheyDoNotConcernIt()
    {
        // Arrange
        EditorVersion other = EditorVersion.Parse("2022.3.62f3");
        UpdateState state = UpdateState.Empty.WithSnoozeUntilOpened(Target, Now);

        // Act
        UpdateState changed = state
            .WithSkipped(other)
            .WithoutSkipped(other)
            .WithSnooze(other, Now.AddHours(1), Now)
            .WithoutSnooze(other)
            .WithNotifiedMinorRelease(new ReleaseLine(6000, 7))
            .WithPinned("C:/Projects/Kiosk", true);

        // Assert
        Assert.Equal([Target], changed.SnoozesUntilOpened.Keys);
    }

    [Fact]
    public void WithSnooze_DropsExpiredSnoozes_WhenAnotherVersionIsSnoozed()
    {
        // Arrange
        EditorVersion other = EditorVersion.Parse("2022.3.62f3");
        UpdateState state = UpdateState.Empty.WithSnooze(other, Now.AddMinutes(-1), Now.AddDays(-1));

        // Act
        UpdateState changed = state.WithSnooze(Target, Now.AddHours(1), Now);

        // Assert
        Assert.Equal([Target], changed.Snoozes.Keys);
        Assert.Single(state.Snoozes);
    }

    [Fact]
    public void WithSkipped_RemovesTheVersionsSnooze_WhenItWasSnoozed()
    {
        // Arrange
        UpdateState state = UpdateState.Empty.WithSnooze(Target, Now.AddHours(1), Now);

        // Act
        UpdateState changed = state.WithSkipped(Target);

        // Assert
        Assert.True(changed.IsSkipped(Target));
        Assert.Empty(changed.Snoozes);
        Assert.False(state.IsSkipped(Target));
    }

    [Fact]
    public void WithNotifiedMinorRelease_RecordsTheLine_WhenCalledTwice()
    {
        // Act
        UpdateState state = UpdateState.Empty
            .WithNotifiedMinorRelease(new ReleaseLine(6000, 7))
            .WithNotifiedMinorRelease(new ReleaseLine(6000, 7));

        // Assert
        Assert.True(state.WasNotified(new ReleaseLine(6000, 7)));
        Assert.Single(state.NotifiedMinorReleases);
        Assert.False(UpdateState.Empty.WasNotified(new ReleaseLine(6000, 7)));
    }

    [Fact]
    public void WithoutSkipped_OffersTheVersionAgain_WhenItWasSkipped()
    {
        // Arrange
        EditorVersion other = EditorVersion.Parse("2022.3.62f3");
        UpdateState state = UpdateState.Empty.WithSkipped(Target).WithSkipped(other);

        // Act
        UpdateState changed = state.WithoutSkipped(Target);

        // Assert
        Assert.False(changed.IsSkipped(Target));
        Assert.True(changed.IsSkipped(other));
        Assert.True(state.IsSkipped(Target));
    }

    [Fact]
    public void WithoutSnooze_EndsOnlyThatSnooze_WhenSeveralAreSnoozed()
    {
        // Arrange
        EditorVersion other = EditorVersion.Parse("2022.3.62f3");
        UpdateState state = UpdateState.Empty
            .WithSnooze(Target, Now.AddHours(1), Now)
            .WithSnooze(other, Now.AddHours(2), Now);

        // Act
        UpdateState changed = state.WithoutSnooze(Target);

        // Assert
        Assert.False(changed.IsSnoozed(Target, Now));
        Assert.True(changed.IsSnoozed(other, Now));
        Assert.True(state.IsSnoozed(Target, Now));
    }

    [Fact]
    public void WithPinned_PinsAndUnpinsAProject_WhenCalled()
    {
        // Arrange
        UpdateState state = UpdateState.Empty;

        // Act
        UpdateState pinned = state.WithPinned("C:/Projects/Racer", true);
        UpdateState unpinned = pinned.WithPinned("C:/Projects/Racer", false);

        // Assert
        Assert.True(pinned.IsPinned("C:/Projects/Racer"));
        Assert.False(pinned.IsPinned("C:/Projects/Other"));
        Assert.False(unpinned.IsPinned("C:/Projects/Racer"));
        Assert.False(state.IsPinned("C:/Projects/Racer"));
    }

    [Fact]
    public void WithSkipped_KeepsThePins_WhenAVersionIsSkipped()
    {
        // Arrange
        DateTimeOffset now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        UpdateState state = UpdateState.Empty.WithPinned("C:/Projects/Racer", true);

        // Act
        UpdateState changed = state
            .WithSkipped(EditorVersion.Parse("6000.3.30f1"))
            .WithSnooze(EditorVersion.Parse("2022.3.62f3"), now.AddHours(1), now)
            .WithNotifiedMinorRelease(new ReleaseLine(6000, 7))
            .WithoutSkipped(EditorVersion.Parse("6000.3.30f1"))
            .WithoutSnooze(EditorVersion.Parse("2022.3.62f3"));

        // Assert
        Assert.Equal(["C:/Projects/Racer"], changed.PinnedProjects);
    }
}
