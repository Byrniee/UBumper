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
        string path = AppDataDirectory.Resolve(HostPlatform.Windows, Environment(ConfigHome), Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(RoamingAppData, "UBumper"), path);
    }

    [Fact]
    public void Resolve_UsesLibraryApplicationSupport_WhenOnMacOS()
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.MacOS, Environment(ConfigHome), Home, RoamingAppData);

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

    [Theory]
    [InlineData(nameof(HostPlatform.Windows))]
    [InlineData(nameof(HostPlatform.MacOS))]
    [InlineData(nameof(HostPlatform.Linux))]
    public void Resolve_UsesOverride_WhenUBumperDataDirIsAFullPath(string platformName)
    {
        // Arrange
        HostPlatform platform = Enum.Parse<HostPlatform>(platformName);
        string overridePath = Path.Combine(Path.GetTempPath(), "ubumper-manual-test");

        // Act
        string path = AppDataDirectory.Resolve(platform, Environment(ConfigHome, overridePath), Home, RoamingAppData);

        // Assert
        Assert.Equal(overridePath, path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative/data")]
    public void Resolve_IgnoresOverride_WhenUBumperDataDirIsEmptyOrRelative(string overridePath)
    {
        // Act
        string path = AppDataDirectory.Resolve(HostPlatform.Windows, Environment(ConfigHome, overridePath), Home, RoamingAppData);

        // Assert
        Assert.Equal(Path.Combine(RoamingAppData, "UBumper"), path);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/data")]
    public void IsOverrideActive_ReturnsFalse_WhenUBumperDataDirIsMissingEmptyOrRelative(string? overridePath)
    {
        // Act
        bool active = AppDataDirectory.IsOverrideActive(Environment(ConfigHome, overridePath));

        // Assert
        Assert.False(active);
    }

    [Fact]
    public void IsOverrideActive_ReturnsTrue_WhenUBumperDataDirIsAFullPath()
    {
        // Arrange
        string overridePath = Path.Combine(Path.GetTempPath(), "ubumper-manual-test");

        // Act
        bool active = AppDataDirectory.IsOverrideActive(Environment(ConfigHome, overridePath));

        // Assert
        Assert.True(active);
    }

    private static Func<string, string?> Environment(string? configHome, string? dataDirectory = null)
    {
        return name => name switch
        {
            "XDG_CONFIG_HOME" => configHome,
            "UBUMPER_DATA_DIR" => dataDirectory,
            _ => null,
        };
    }
}
