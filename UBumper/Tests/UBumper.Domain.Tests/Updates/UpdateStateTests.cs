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
}
