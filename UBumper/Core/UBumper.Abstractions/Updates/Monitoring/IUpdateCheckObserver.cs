using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Domain.Results;

namespace UBumper.Abstractions.Updates.Monitoring;

/// <summary>
/// Hears what the background update checks are doing. Implemented by the user interface; called from a
/// background thread, so an implementation must move to its own thread itself.
/// </summary>
public interface IUpdateCheckObserver
{
    /// <summary>
    /// A check has started.
    /// </summary>
    void CheckStarted();

    /// <summary>
    /// A check finished. Partial failures are in <see cref="CheckForUpdatesResponse.Problems"/>.
    /// </summary>
    /// <param name="response">What the check found.</param>
    /// <param name="checkedAt">When it finished.</param>
    void CheckCompleted(CheckForUpdatesResponse response, DateTimeOffset checkedAt);

    /// <summary>
    /// A check failed as a whole.
    /// </summary>
    /// <param name="error">Why it failed.</param>
    /// <param name="failedAt">When it failed.</param>
    void CheckFailed(OperationError error, DateTimeOffset failedAt);

    /// <summary>
    /// No check was made because the Unity CLI is missing or too old.
    /// </summary>
    /// <param name="availability">What was found.</param>
    void CliUnavailable(CheckCliAvailableResponse availability);

    /// <summary>
    /// The next scheduled check has been set.
    /// </summary>
    /// <param name="dueAt">When it will run, unless one is asked for sooner.</param>
    void NextCheckScheduled(DateTimeOffset dueAt);

    /// <summary>
    /// The check for a newer U-Bumper answered. It is not called when that check failed, so the last answer stands.
    /// </summary>
    /// <param name="response">The answer.</param>
    void AppReleaseChecked(CheckForAppReleaseResponse response);
}
