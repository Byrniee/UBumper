namespace UBumper.Domain.Editors;

/// <summary>
/// The stage an editor install has reached.
/// </summary>
public enum InstallPhase
{
    /// <summary>
    /// The install has started but has not reported a stage yet.
    /// </summary>
    Starting = 0,

    /// <summary>
    /// The editor and its modules are downloading; the percentage is meaningful.
    /// </summary>
    Downloading = 1,

    /// <summary>
    /// The installers are running. Unity's installers report no progress, so this stage is indeterminate.
    /// </summary>
    Installing = 2,
}
