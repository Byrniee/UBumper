namespace UBumper.Abstractions.Platform;

/// <summary>
/// The folder U-Bumper keeps its settings and state in.
/// </summary>
public interface IDataFolder
{
    /// <summary>
    /// Gets the folder's full path. It may not exist yet.
    /// </summary>
    string Path { get; }

    /// <summary>
    /// Gets a value indicating whether the folder was chosen with the <c>UBUMPER_DATA_DIR</c> override, as in a
    /// manual test run. U-Bumper then leaves settings outside the folder, such as the start-at-login entry, alone.
    /// </summary>
    bool IsOverridden { get; }
}
