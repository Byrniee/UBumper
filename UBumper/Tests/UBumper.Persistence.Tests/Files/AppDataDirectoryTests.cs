using UBumper.Persistence.Files;

namespace UBumper.Persistence.Tests.Files;

public sealed class AppDataDirectoryTests
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "home", "ada");
    private static readonly string RoamingAppData = Path.Combine(Path.GetTempPath(), "Roaming");
    private static readonly string ConfigHome = Path.Combine(Path.GetTempPath(), "xdg-config");

    [Fact]
    public void Resolve_UsesAppDataUBumper_WhenOnWindows()
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.Windows, _ => ConfigHome, Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(RoamingAppData, "UBumper"), path);
    }

    [Fact]
    public void Resolve_UsesLibraryApplicationSupport_WhenOnMacOS()
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.MacOS, _ => ConfigHome, Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(Home, "Library", "Application Support", "UBumper"), path);
    }

    [Fact]
    public void Resolve_UsesXdgConfigHome_WhenOnLinuxAndItIsSet()
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.Linux, Environment(ConfigHome), Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(ConfigHome, "ubumper"), path);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/config")]
    public void Resolve_FallsBackToDotConfig_WhenOnLinuxAndXdgConfigHomeIsUnsetOrRelative(string? configHome)
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.Linux, Environment(configHome), Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(Home, ".config", "ubumper"), path);
    }

    private static Func<string, string?> Environment(string? configHome)
    {
        return name => name == "XDG_CONFIG_HOME" ? configHome : null;
    }
}
