using UBumper.Domain.Results;

namespace UBumper.Platform.Startup;

/// <summary>
/// Where the start-at-login entries live and what they start. Tests point these at temporary folders and a test
/// registry key, so they never touch the real machine's entries.
/// </summary>
/// <param name="ExecutablePath">The U-Bumper executable the entry starts, or <see langword="null"/> when unknown.</param>
/// <param name="WindowsRunKeyPath">The registry key under <c>HKEY_CURRENT_USER</c> that holds the Windows entry.</param>
/// <param name="WindowsValueName">The name of the Windows registry value.</param>
/// <param name="LaunchAgentsDirectory">The folder that holds the macOS LaunchAgent.</param>
/// <param name="AutostartDirectory">The folder that holds the Linux autostart file.</param>
internal sealed record StartAtLoginOptions(
    string? ExecutablePath,
    string WindowsRunKeyPath,
    string WindowsValueName,
    string LaunchAgentsDirectory,
    string AutostartDirectory)
{
    /// <summary>
    /// The registry key Windows reads at login, under <c>HKEY_CURRENT_USER</c>.
    /// </summary>
    internal const string DefaultWindowsRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// The name of the Windows registry value.
    /// </summary>
    internal const string DefaultWindowsValueName = "UBumper";

    /// <summary>
    /// Works out the options for the current user from the running process and the environment.
    /// </summary>
    /// <returns>The options.</returns>
    public static StartAtLoginOptions ForCurrentUser()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new StartAtLoginOptions(
            Environment.ProcessPath,
            DefaultWindowsRunKeyPath,
            DefaultWindowsValueName,
            Path.Combine(home, "Library", "LaunchAgents"),
            ResolveAutostartDirectory(Environment.GetEnvironmentVariable, home));
    }

    /// <summary>
    /// Gets the executable the entry should start.
    /// </summary>
    /// <returns>The executable's full path, or the reason there is none to use.</returns>
    public OperationResult<string> GetExecutablePath()
    {
        if (string.IsNullOrWhiteSpace(ExecutablePath) || !Path.IsPathFullyQualified(ExecutablePath))
        {
            return OperationResult<string>.Failure(ErrorKind.Failed, "The location of the U-Bumper app is not known.");
        }

        if (string.Equals(Path.GetFileNameWithoutExtension(ExecutablePath), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult<string>.Failure(
                ErrorKind.Failed,
                "U-Bumper is running through the dotnet command, so there is no app to start at login. Run the U-Bumper app itself.");
        }

        return OperationResult<string>.Success(Path.GetFullPath(ExecutablePath));
    }

    /// <summary>
    /// Works out the Linux autostart folder: <c>$XDG_CONFIG_HOME/autostart</c>, or <c>~/.config/autostart</c>
    /// when <c>XDG_CONFIG_HOME</c> is unset or relative, which the XDG spec says to ignore.
    /// </summary>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="homeDirectory">The user's home folder.</param>
    /// <returns>The folder's full path.</returns>
    internal static string ResolveAutostartDirectory(Func<string, string?> getEnvironmentVariable, string homeDirectory)
    {
        string? configHome = getEnvironmentVariable("XDG_CONFIG_HOME");
        return !string.IsNullOrWhiteSpace(configHome) && Path.IsPathFullyQualified(configHome)
            ? Path.Combine(configHome, "autostart")
            : Path.Combine(homeDirectory, ".config", "autostart");
    }
}
