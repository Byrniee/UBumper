namespace UBumper.Abstractions.Cli.CheckCliAvailable;

/// <summary>
/// Whether the Unity CLI can be used.
/// </summary>
public enum CliAvailability
{
    /// <summary>
    /// A supported version is installed.
    /// </summary>
    Available = 0,

    /// <summary>
    /// No <c>unity</c> executable was found.
    /// </summary>
    NotFound = 1,

    /// <summary>
    /// The installed version is older than the minimum U-Bumper supports.
    /// </summary>
    TooOld = 2,
}
