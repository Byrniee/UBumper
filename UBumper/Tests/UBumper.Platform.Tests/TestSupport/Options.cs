using UBumper.Platform.Startup;

namespace UBumper.Platform.Tests.TestSupport;

/// <summary>
/// Builds <see cref="StartAtLoginOptions"/> that point only at test locations.
/// </summary>
internal static class Options
{
    /// <summary>
    /// The test registry key's parent, under <c>HKEY_CURRENT_USER</c>.
    /// </summary>
    public const string TestRegistryRoot = @"Software\UBumper.Tests";

    public static StartAtLoginOptions For(TempDirectory folder, string? executablePath, string? registryKey = null)
    {
        return new StartAtLoginOptions(
            executablePath,
            registryKey ?? TestRegistryRoot + @"\unused",
            "UBumper",
            folder.Combine("LaunchAgents"),
            folder.Combine("autostart"));
    }

    /// <summary>
    /// A fully qualified executable path on the current operating system, with a space in it.
    /// </summary>
    public static string Executable(string name = "UBumper")
    {
        return OperatingSystem.IsWindows()
            ? $@"C:\Program Files\U-Bumper\{name}.exe"
            : $"/Applications/U Bumper.app/Contents/MacOS/{name}";
    }
}
