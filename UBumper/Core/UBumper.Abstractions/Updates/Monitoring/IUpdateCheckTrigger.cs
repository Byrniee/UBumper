namespace UBumper.Abstractions.Updates.Monitoring;

/// <summary>
/// Asks the background update checks to run one now.
/// </summary>
public interface IUpdateCheckTrigger
{
    /// <summary>
    /// Asks for a check now. Checks never overlap: while one is running, the request is ignored, since its result
    /// is about to arrive.
    /// </summary>
    /// <returns><see langword="true"/> when a check will start; <see langword="false"/> when one is already
    /// running or the checks have stopped.</returns>
    bool RequestCheck();
}
