using Moq;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Preferences.GetPreferences;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Domain.Preferences;
using UBumper.Domain.Results;
using UBumper.Scheduling.Tests.TestSupport;
using UBumper.Scheduling.Updates;

namespace UBumper.Scheduling.Tests.Updates;

public sealed class UpdateCheckSchedulerTests
{
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(100);

    [Fact]
    public async Task RunAsync_DoesNotCheck_WhenTheStartupDelayHasNotPassed()
    {
        // Arrange
        using SchedulerHarness harness = new();

        // Act
        harness.StartScheduler();
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay - TimeSpan.FromSeconds(1));
        await Task.Delay(Settle, TestContext.Current.CancellationToken);

        // Assert
        harness.VerifyChecks(0);
        Assert.False(harness.Observer.HasPending());
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_ChecksOnceAndSchedulesTheNext_WhenTheStartupDelayHasPassed()
    {
        // Arrange
        using SchedulerHarness harness = new();

        // Act
        ObservedEvent scheduled = await harness.RunFirstCheckAsync();

        // Assert
        harness.VerifyChecks(1);
        Assert.Equal(SchedulerHarness.Start + UpdateCheckScheduler.StartupDelay + harness.PollInterval, scheduled.At);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_ChecksAgain_WhenThePollIntervalHasPassed()
    {
        // Arrange
        using SchedulerHarness harness = new();
        await harness.RunFirstCheckAsync();

        // Act
        harness.Time.Advance(harness.PollInterval - TimeSpan.FromMinutes(1));
        await Task.Delay(Settle, TestContext.Current.CancellationToken);
        int checksBeforeInterval = harness.CheckForUpdates.Invocations.Count;
        harness.Time.Advance(TimeSpan.FromMinutes(1));
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);

        // Assert
        Assert.Equal(1, checksBeforeInterval);
        harness.VerifyChecks(2);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_UsesTheNewInterval_WhenThePollIntervalChangesBetweenChecks()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.PollInterval = TimeSpan.FromHours(6);
        await harness.RunFirstCheckAsync();
        harness.PollInterval = TimeSpan.FromHours(1);

        // Act
        harness.Time.Advance(TimeSpan.FromHours(6));
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);
        ObservedEvent scheduled = await harness.Observer.NextAsync(ObservedEventKind.Scheduled);

        // Assert
        Assert.Equal(harness.Time.GetUtcNow() + TimeSpan.FromHours(1), scheduled.At);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_UsesTheDefaultInterval_WhenThePreferencesCannotBeRead()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.GetPreferences
            .Setup(handler => handler.HandleAsync(It.IsAny<GetPreferencesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<GetPreferencesResponse>.Failure(ErrorKind.Failed, "disk"));

        // Act
        ObservedEvent scheduled = await harness.RunFirstCheckAsync();

        // Assert
        Assert.Equal(harness.Time.GetUtcNow() + UserPreferences.DefaultPollInterval, scheduled.At);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RequestCheck_StartsACheckAtOnce_WhenWaitingForTheNextCheck()
    {
        // Arrange
        using SchedulerHarness harness = new();
        await harness.RunFirstCheckAsync();

        // Act
        bool accepted = harness.Signal.RequestCheck();
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);

        // Assert
        Assert.True(accepted);
        harness.VerifyChecks(2);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RequestCheck_StartsTheFirstCheckEarly_WhenStillInTheStartupDelay()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.StartScheduler();

        // Act
        bool accepted = harness.Signal.RequestCheck();
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);

        // Assert
        Assert.True(accepted);
        harness.VerifyChecks(1);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RequestCheck_IsIgnored_WhenACheckIsRunning()
    {
        // Arrange
        using SchedulerHarness harness = new();
        TaskCompletionSource<OperationResult<CheckForUpdatesResponse>> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        harness.CheckForUpdates
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .Returns(pending.Task);
        harness.StartScheduler();
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);

        // Act
        bool accepted = harness.Signal.RequestCheck();
        pending.SetResult(OperationResult<CheckForUpdatesResponse>.Success(SchedulerHarness.EmptyResponse));
        await harness.Observer.NextAsync(ObservedEventKind.Completed);
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);
        await Task.Delay(Settle, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(accepted);
        harness.VerifyChecks(1);
        Assert.False(harness.Observer.HasPending());
        await harness.StopAsync();
    }

    [Fact]
    public async Task RequestCheck_ReturnsFalse_WhenTheSchedulerHasStopped()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.StartScheduler();
        await harness.StopAsync();

        // Act
        bool accepted = harness.Signal.RequestCheck();

        // Assert
        Assert.False(accepted);
    }

    [Fact]
    public async Task RunAsync_StopsQuietly_WhenCancelledDuringACheck()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckForUpdates
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .Returns<CheckForUpdatesRequest, CancellationToken>(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return OperationResult<CheckForUpdatesResponse>.Success(SchedulerHarness.EmptyResponse);
            });
        harness.StartScheduler();
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);

        // Act
        await harness.StopAsync();

        // Assert
        Assert.True(harness.Running.IsCompletedSuccessfully);
        Assert.False(harness.Observer.HasPending());
    }

    [Fact]
    public async Task RunAsync_StopsQuietly_WhenCancelledWhileWaiting()
    {
        // Arrange
        using SchedulerHarness harness = new();
        await harness.RunFirstCheckAsync();

        // Act
        await harness.StopAsync();

        // Assert
        Assert.True(harness.Running.IsCompletedSuccessfully);
        harness.VerifyChecks(1);
    }

    [Fact]
    public async Task RunAsync_ReportsCliUnavailableAndSkipsTheCheck_WhenTheCliIsMissing()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckCli
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckCliAvailableRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.NotFound, null, new Version(1, 3))));
        harness.StartScheduler();

        // Act
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.CliUnavailable);
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);

        // Assert
        harness.VerifyChecks(0);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_ReportsFailureAndKeepsGoing_WhenTheCheckFails()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckForUpdates
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckForUpdatesResponse>.Failure(ErrorKind.Timeout, "too slow"));
        harness.StartScheduler();

        // Act
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        ObservedEvent failed = await harness.Observer.NextAsync(ObservedEventKind.Failed);
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);

        // Assert
        Assert.Equal(ErrorKind.Timeout, failed.Error?.Kind);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_ReportsFailureAndKeepsGoing_WhenTheCheckThrows()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckForUpdates
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForUpdatesRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        harness.StartScheduler();

        // Act
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        ObservedEvent failed = await harness.Observer.NextAsync(ObservedEventKind.Failed);
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);

        // Assert
        Assert.Equal("boom", failed.Error?.Message);
        await harness.StopAsync();
    }

    [Fact]
    public async Task PollIntervalChanged_MovesTheNextCheck_WhenTheNewIntervalIsShorter()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.PollInterval = TimeSpan.FromHours(6);
        ObservedEvent first = await harness.RunFirstCheckAsync();
        DateTimeOffset checkedAt = first.At!.Value - TimeSpan.FromHours(6);
        harness.Time.Advance(TimeSpan.FromMinutes(30));
        harness.PollInterval = TimeSpan.FromHours(1);

        // Act
        harness.Signal.PollIntervalChanged();
        ObservedEvent rescheduled = await harness.Observer.NextAsync(ObservedEventKind.Scheduled);
        harness.Time.Advance(TimeSpan.FromMinutes(30));
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);

        // Assert
        Assert.Equal(checkedAt + TimeSpan.FromHours(1), rescheduled.At);
        harness.VerifyChecks(2);
        await harness.StopAsync();
    }

    [Fact]
    public async Task PollIntervalChanged_ChecksAtOnce_WhenTheNewIntervalHasAlreadyPassed()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.PollInterval = TimeSpan.FromHours(6);
        await harness.RunFirstCheckAsync();
        harness.Time.Advance(TimeSpan.FromHours(2));
        harness.PollInterval = TimeSpan.FromHours(1);

        // Act
        harness.Signal.PollIntervalChanged();
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.Completed);

        // Assert
        harness.VerifyChecks(2);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_ReportsTheAppRelease_WhenTheCliIsMissing()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckCli
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckCliAvailableRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.NotFound, null, new Version(1, 3))));

        // Act
        harness.StartScheduler();
        harness.Time.Advance(UpdateCheckScheduler.StartupDelay);
        await harness.Observer.NextAsync(ObservedEventKind.Started);
        await harness.Observer.NextAsync(ObservedEventKind.CliUnavailable);
        await harness.Observer.NextAsync(ObservedEventKind.Scheduled);

        // Assert
        Assert.Single(harness.Observer.AppReleases);
        await harness.StopAsync();
    }

    [Fact]
    public async Task RunAsync_LeavesTheUnityCheckAlone_WhenLookingForTheAppReleaseFails()
    {
        // Arrange
        using SchedulerHarness harness = new();
        harness.CheckForAppRelease
            .Setup(handler => handler.HandleAsync(It.IsAny<CheckForAppReleaseRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        await harness.RunFirstCheckAsync();

        // Assert
        Assert.Empty(harness.Observer.AppReleases);
        await harness.StopAsync();
    }
}
