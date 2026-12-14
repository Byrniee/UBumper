using System.Reflection;
using UBumper.Domain.AppReleases;

namespace UBumper.Desktop.Services;

/// <summary>
/// Reads the running version from this assembly, where the build put it.
/// </summary>
internal sealed class AssemblyRunningAppVersion : IRunningAppVersion
{
    /// <inheritdoc />
    public AppVersion? Version { get; } = Read(typeof(AssemblyRunningAppVersion).Assembly);

    private static AppVersion? Read(Assembly assembly)
    {
        string? text = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return AppVersion.TryParse(text, out AppVersion? version) ? version : null;
    }
}
