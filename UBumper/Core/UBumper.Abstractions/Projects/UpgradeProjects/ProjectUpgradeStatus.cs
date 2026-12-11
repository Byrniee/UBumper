namespace UBumper.Abstractions.Projects.UpgradeProjects;

/// <summary>
/// Where one project is in an upgrade run.
/// </summary>
public enum ProjectUpgradeStatus
{
    /// <summary>
    /// Waiting for its turn.
    /// </summary>
    Waiting = 0,

    /// <summary>
    /// Being moved now.
    /// </summary>
    Upgrading = 1,

    /// <summary>
    /// Moved to the target.
    /// </summary>
    Upgraded = 2,

    /// <summary>
    /// Left alone, for the reason given (open in an editor, already on the target, ...).
    /// </summary>
    Skipped = 3,

    /// <summary>
    /// The move was tried and failed.
    /// </summary>
    Failed = 4,

    /// <summary>
    /// Not started because the run was cancelled first.
    /// </summary>
    NotStarted = 5,
}
