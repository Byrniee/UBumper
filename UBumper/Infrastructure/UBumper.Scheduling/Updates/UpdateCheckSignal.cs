using UBumper.Abstractions.Updates.Monitoring;

namespace UBumper.Scheduling.Updates;

/// <summary>
/// Carries "check now" requests and poll-interval changes to the <see cref="UpdateCheckScheduler"/> and knows
/// whether a check is running. Kept apart from the scheduler so the user interface can ask for a check without depending on the scheduler,
/// which itself reports to the user interface.
/// </summary>
internal sealed class UpdateCheckSignal : IUpdateCheckTrigger, IUpdateScheduleNotifier, IDisposable
{
    private readonly SemaphoreSlim _requested = new(0, 1);
    private readonly SemaphoreSlim _rescheduled = new(0, 1);
    private int _isChecking;
    private int _isStopped;

    /// <inheritdoc />
    public bool RequestCheck()
    {
        if (Volatile.Read(ref _isStopped) == 1 || Volatile.Read(ref _isChecking) == 1)
        {
            return false;
        }

        try
        {
            _requested.Release();
        }
        catch (SemaphoreFullException)
        {
            // A request is already waiting; one check answers both.
        }
        catch (ObjectDisposedException)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public void PollIntervalChanged()
    {
        if (Volatile.Read(ref _isStopped) == 1)
        {
            return;
        }

        try
        {
            _rescheduled.Release();
        }
        catch (SemaphoreFullException)
        {
            // A change is already waiting; the interval is read again once for both.
        }
        catch (ObjectDisposedException)
        {
            // Shutting down.
        }
    }

    /// <summary>
    /// Waits for a poll-interval change.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>A task that completes when the poll interval has changed.</returns>
    public Task WaitForRescheduleAsync(CancellationToken cancellationToken)
    {
        return _rescheduled.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Waits for a request.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>A task that completes when a check is asked for.</returns>
    public Task WaitAsync(CancellationToken cancellationToken)
    {
        return _requested.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Marks a check as started, dropping any request made before it: this check answers it.
    /// </summary>
    public void CheckStarting()
    {
        Volatile.Write(ref _isChecking, 1);
        while (_requested.Wait(0))
        {
        }
    }

    /// <summary>
    /// Marks the running check as finished.
    /// </summary>
    public void CheckFinished()
    {
        Volatile.Write(ref _isChecking, 0);
    }

    /// <summary>
    /// Marks the checks as stopped for good; later requests are refused.
    /// </summary>
    public void Stop()
    {
        Volatile.Write(ref _isStopped, 1);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _requested.Dispose();
        _rescheduled.Dispose();
    }
}
