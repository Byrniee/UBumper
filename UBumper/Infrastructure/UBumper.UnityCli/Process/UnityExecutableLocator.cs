namespace UBumper.UnityCli.Process;

/// <summary>
/// Finds the <c>unity</c> CLI executable on this machine.
/// </summary>
internal sealed class UnityExecutableLocator : IUnityExecutableLocator
{
    private readonly Func<string, string?> _getEnvironmentVariable;
    private readonly Func<string, bool> _fileExists;
    private readonly bool _isWindows;
    private readonly string _homeDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityExecutableLocator"/> class for this machine.
    /// </summary>
    public UnityExecutableLocator()
        : this(
            Environment.GetEnvironmentVariable,
            File.Exists,
            OperatingSystem.IsWindows(),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityExecutableLocator"/> class with a given environment.
    /// </summary>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="fileExists">Says whether a file exists.</param>
    /// <param name="isWindows">Whether to search as on Windows.</param>
    /// <param name="homeDirectory">The user's home directory.</param>
    public UnityExecutableLocator(Func<string, string?> getEnvironmentVariable, Func<string, bool> fileExists, bool isWindows, string homeDirectory)
    {
        _getEnvironmentVariable = getEnvironmentVariable;
        _fileExists = fileExists;
        _isWindows = isWindows;
        _homeDirectory = homeDirectory;
    }

    /// <inheritdoc />
    public string? Locate()
    {
        foreach (string candidate in Candidates())
        {
            if (_fileExists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private IEnumerable<string> Candidates()
    {
        string fileName = _isWindows ? "unity.exe" : "unity";
        char pathSeparator = _isWindows ? ';' : ':';
        string? path = _getEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(path))
        {
            foreach (string directory in path.Split(pathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                yield return Path.Combine(directory.Trim('"'), fileName);
            }
        }

        if (_isWindows)
        {
            string? localAppData = _getEnvironmentVariable("LOCALAPPDATA");
            if (!string.IsNullOrEmpty(localAppData))
            {
                yield return Path.Combine(localAppData, "Unity", "bin", fileName);
            }

            yield break;
        }

        // A tray app started at login on macOS does not get the shell's PATH, so the usual
        // install locations are checked too.
        yield return Path.Combine(_homeDirectory, ".local", "bin", fileName);
        yield return Path.Combine(_homeDirectory, ".unity", "bin", fileName);
        yield return Path.Combine("/usr/local/bin", fileName);
        yield return Path.Combine("/opt/homebrew/bin", fileName);
        yield return Path.Combine("/usr/bin", fileName);
    }
}
