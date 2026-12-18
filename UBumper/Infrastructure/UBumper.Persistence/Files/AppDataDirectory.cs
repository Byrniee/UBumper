using UBumper.Abstractions.Platform;

namespace UBumper.Persistence.Files;

/// <summary>
/// The per-user folder U-Bumper keeps its files in: <c>%APPDATA%\UBumper</c> on Windows,
/// <c>~/Library/Application Support/UBumper</c> on macOS, and <c>$XDG_CONFIG_HOME/ubumper</c> (falling back to
/// <c>~/.config/ubumper</c>) on Linux. The <see cref="OverrideVariable"/> environment variable, when it holds a
/// full path, replaces all of these, so manual tests never touch the user's real files.
/// </summary>
internal sealed class AppDataDirectory : IAppDataDirectory, IDataFolder
{
    /// <summary>
    /// The folder name on Windows and macOS.
    /// </summary>
    internal const string FolderName = "UBumper";

    /// <summary>
    /// The folder name on Linux, lower case by convention.
    /// </summary>
    internal const string LinuxFolderName = "ubumper";

    /// <summary>
    /// The environment variable that overrides the folder on every platform.
    /// </summary>
    internal const string OverrideVariable = "UBUMPER_DATA_DIR";

    /// <summary>
    /// Initializes a new instance of the <see cref="AppDataDirectory"/> class.
    /// </summary>
    /// <param name="path">The full path of the folder.</param>
    /// <param name="isOverridden">Whether the path came from <see cref="OverrideVariable"/>.</param>
    public AppDataDirectory(string path, bool isOverridden = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Path = path;
        IsOverridden = isOverridden;
    }

    /// <inheritdoc />
    public string Path { get; }

    /// <inheritdoc />
    public bool IsOverridden { get; }

    /// <summary>
    /// Creates the folder for the current user on the current operating system.
    /// </summary>
    /// <returns>The folder.</returns>
    public static AppDataDirectory ForCurrentUser()
    {
        HostPlatform platform = OperatingSystem.IsWindows()
            ? HostPlatform.Windows
            : OperatingSystem.IsMacOS() ? HostPlatform.MacOS : HostPlatform.Linux;
        return new AppDataDirectory(
            Resolve(
                platform,
                Environment.GetEnvironmentVariable,
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
            IsOverrideActive(Environment.GetEnvironmentVariable));
    }

    /// <summary>
    /// Works out whether <see cref="OverrideVariable"/> picks the folder: it holds a full path.
    /// </summary>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <returns><see langword="true"/> when the override is in effect.</returns>
    internal static bool IsOverrideActive(Func<string, string?> getEnvironmentVariable)
    {
        string? overridePath = getEnvironmentVariable(OverrideVariable);
        return !string.IsNullOrWhiteSpace(overridePath) && System.IO.Path.IsPathFullyQualified(overridePath);
    }

    /// <summary>
    /// Works out the folder path for a platform. A relative <see cref="OverrideVariable"/> is ignored.
    /// </summary>
    /// <param name="platform">The operating system family.</param>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="homeDirectory">The user's home folder.</param>
    /// <param name="roamingAppData">The Windows roaming application data folder (<c>%APPDATA%</c>).</param>
    /// <returns>The full path of the folder.</returns>
    internal static string Resolve(
        HostPlatform platform,
        Func<string, string?> getEnvironmentVariable,
        string homeDirectory,
        string roamingAppData)
    {
        if (IsOverrideActive(getEnvironmentVariable))
        {
            return System.IO.Path.GetFullPath(getEnvironmentVariable(OverrideVariable)!);
        }

        switch (platform)
        {
            case HostPlatform.Windows:
                return System.IO.Path.Combine(roamingAppData, FolderName);
            case HostPlatform.MacOS:
                return System.IO.Path.Combine(homeDirectory, "Library", "Application Support", FolderName);
            default:
                // The XDG spec says a relative XDG_CONFIG_HOME is invalid and must be ignored.
                string? configHome = getEnvironmentVariable("XDG_CONFIG_HOME");
                return !string.IsNullOrWhiteSpace(configHome) && System.IO.Path.IsPathFullyQualified(configHome)
                    ? System.IO.Path.Combine(configHome, LinuxFolderName)
                    : System.IO.Path.Combine(homeDirectory, ".config", LinuxFolderName);
        }
    }
}
