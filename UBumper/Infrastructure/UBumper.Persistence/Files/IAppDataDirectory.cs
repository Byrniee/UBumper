namespace UBumper.Persistence.Files;

/// <summary>
/// The folder U-Bumper keeps its files in.
/// </summary>
internal interface IAppDataDirectory
{
    /// <summary>
    /// Gets the full path of the folder. It may not exist yet.
    /// </summary>
    string Path { get; }
}
