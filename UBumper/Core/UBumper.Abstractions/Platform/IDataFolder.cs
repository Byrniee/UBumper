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
}
