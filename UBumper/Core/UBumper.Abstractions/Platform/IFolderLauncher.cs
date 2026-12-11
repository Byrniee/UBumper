namespace UBumper.Abstractions.Platform;

/// <summary>
/// Opens a folder in the operating system's file manager.
/// </summary>
public interface IFolderLauncher
{
    /// <summary>
    /// Opens a folder, creating it first when it does not exist.
    /// </summary>
    /// <param name="path">The folder's full path.</param>
    /// <returns><see langword="true"/> when the file manager was started.</returns>
    bool Open(string path);
}
