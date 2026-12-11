using UBumper.Scheduling.Updates;

namespace UBumper.Scheduling.Tests.Updates;

public sealed class UpdateCheckSignalTests
{
    [Fact]
    public async Task RequestCheck_WakesTheWaiter_WhenNoCheckIsRunning()
    {
        // Arrange
        using UpdateCheckSignal signal = new();
        Task waiting = signal.WaitAsync(TestContext.Current.CancellationToken);

        // Act
        bool accepted = signal.RequestCheck();

        // Assert
        Assert.True(accepted);
        await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void RequestCheck_ReturnsFalse_WhenACheckIsRunning()
    {
        // Arrange
        using UpdateCheckSignal signal = new();
        signal.CheckStarting();

        // Act
        bool accepted = signal.RequestCheck();

        // Assert
        Assert.False(accepted);
    }

    [Fact]
    public void CheckStarting_DropsEarlierRequests_WhenARequestIsWaiting()
    {
        // Arrange
        using UpdateCheckSignal signal = new();
        signal.RequestCheck();

        // Act
        signal.CheckStarting();
        signal.CheckFinished();
        Task waiting = signal.WaitAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(waiting.IsCompleted);
    }

    [Fact]
    public void RequestCheck_ReturnsFalse_WhenStopped()
    {
        // Arrange
        using UpdateCheckSignal signal = new();
        signal.Stop();

        // Act
        bool accepted = signal.RequestCheck();

        // Assert
        Assert.False(accepted);
    }
}
