using UBumper.Desktop.Tests.TestSupport;
using UBumper.Desktop.ViewModels;
using static UBumper.Desktop.Tests.TestSupport.TestData;

namespace UBumper.Desktop.Tests.ViewModels;

public sealed class NotificationQueueTests
{
    private readonly DesktopMocks _mocks = new();
    private readonly NotificationQueue _queue = new();

    [Fact]
    public void Enqueue_ShowsAtOnce_WhenNothingIsOnScreen()
    {
        // Arrange
        PatchNotificationViewModel popup = Patch("6000.3.30f1");

        // Act
        _queue.Enqueue(popup);

        // Assert
        Assert.Same(popup, _queue.Current);
        Assert.Empty(_queue.Waiting);
    }

    [Fact]
    public void Enqueue_WaitsItsTurn_WhenAnotherPopupIsOnScreen()
    {
        // Arrange
        PatchNotificationViewModel first = Patch("6000.3.30f1");
        PatchNotificationViewModel second = Patch("2022.3.62f3");
        _queue.Enqueue(first);

        // Act
        _queue.Enqueue(second);

        // Assert
        Assert.Same(first, _queue.Current);
        Assert.Equal([second], _queue.Waiting);
    }

    [Fact]
    public void Enqueue_IsIgnored_WhenTheSamePopupIsOnScreen()
    {
        // Arrange
        PatchNotificationViewModel first = Patch("6000.3.30f1");
        _queue.Enqueue(first);

        // Act
        _queue.Enqueue(Patch("6000.3.30f1"));

        // Assert
        Assert.Same(first, _queue.Current);
        Assert.Empty(_queue.Waiting);
    }

    [Fact]
    public void Enqueue_ReplacesTheWaitingCopy_WhenTheSamePopupIsWaiting()
    {
        // Arrange
        _queue.Enqueue(Patch("6000.3.30f1"));
        _queue.Enqueue(Patch("2022.3.62f3"));
        PatchNotificationViewModel fresher = Patch("2022.3.62f3");

        // Act
        _queue.Enqueue(fresher);

        // Assert
        Assert.Equal([fresher], _queue.Waiting);
    }

    [Fact]
    public void Closing_ShowsTheNextPopup_WhenOneIsWaiting()
    {
        // Arrange
        PatchNotificationViewModel first = Patch("6000.3.30f1");
        MinorNotificationViewModel second = _mocks.Factory.CreateMinor(Minor("6000.5.1f1"));
        _queue.Enqueue(first);
        _queue.Enqueue(second);
        NotificationOutcome? outcome = null;
        _queue.NotificationClosed += (_, e) => outcome = e.Outcome;

        // Act
        first.DismissCommand.Execute(null);

        // Assert
        Assert.Same(second, _queue.Current);
        Assert.Equal(NotificationOutcome.Dismissed, outcome);
    }

    [Fact]
    public void Closing_LeavesNothingOnScreen_WhenNothingIsWaiting()
    {
        // Arrange
        PatchNotificationViewModel popup = Patch("6000.3.30f1");
        _queue.Enqueue(popup);

        // Act
        popup.DismissCommand.Execute(null);

        // Assert
        Assert.Null(_queue.Current);
    }

    [Fact]
    public void ShowNow_PutsTheCurrentPopupBackFirst_WhenAnotherIsOnScreen()
    {
        // Arrange
        PatchNotificationViewModel first = Patch("6000.3.30f1");
        PatchNotificationViewModel second = Patch("2022.3.62f3");
        PatchNotificationViewModel third = Patch("2021.3.45f1");
        _queue.Enqueue(first);
        _queue.Enqueue(second);
        _queue.Enqueue(third);

        // Act
        _queue.ShowNow(Patch("2021.3.45f1"));

        // Assert
        Assert.Equal("patch:2021.3.45f1", _queue.Current?.Key);
        Assert.Equal([first, second], _queue.Waiting);
    }

    [Fact]
    public void ShowNow_IgnoresTheOldPopup_WhenItWasPutBackAndThenClosed()
    {
        // Arrange
        PatchNotificationViewModel first = Patch("6000.3.30f1");
        _queue.Enqueue(first);
        _queue.ShowNow(Patch("2022.3.62f3"));
        PatchNotificationViewModel shown = Assert.IsType<PatchNotificationViewModel>(_queue.Current);

        // Act
        first.DismissCommand.Execute(null);

        // Assert
        Assert.Same(shown, _queue.Current);
    }

    [Fact]
    public void RemoveWhere_RemovesTheCurrentAndWaitingMatches_WhenTheyMatch()
    {
        // Arrange
        _queue.Enqueue(Patch("6000.3.30f1"));
        _queue.Enqueue(Patch("2022.3.62f3"));
        _queue.Enqueue(Patch("2021.3.45f1"));

        // Act
        _queue.RemoveWhere(popup => popup.Key != "patch:2021.3.45f1");

        // Assert
        Assert.Equal("patch:2021.3.45f1", _queue.Current?.Key);
        Assert.Empty(_queue.Waiting);
    }

    private PatchNotificationViewModel Patch(string target)
    {
        return _mocks.Factory.CreatePatch(Update(target, "Alpha"));
    }
}
