using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Tests.Process;

public sealed class UnityExecutableLocatorTests
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "home");

    [Fact]
    public void Locate_ReturnsThePathEntry_WhenUnityIsOnThePath()
    {
        // Arrange
        string onPath = Path.Combine("C:", "tools", "unity.exe");
        UnityExecutableLocator locator = CreateLocator(
            new Dictionary<string, string?> { ["PATH"] = $"C:{Path.DirectorySeparatorChar}other;C:{Path.DirectorySeparatorChar}tools", ["LOCALAPPDATA"] = "L" },
            [onPath, Path.Combine("L", "Unity", "bin", "unity.exe")],
            isWindows: true);

        // Act
        string? path = locator.Locate();

        // Assert
        Assert.Equal(Path.Combine($"C:{Path.DirectorySeparatorChar}tools", "unity.exe"), path);
    }

    [Fact]
    public void Locate_ReturnsTheLocalAppDataInstall_WhenUnityIsNotOnThePathOnWindows()
    {
        // Arrange
        string installed = Path.Combine("L", "Unity", "bin", "unity.exe");
        UnityExecutableLocator locator = CreateLocator(
            new Dictionary<string, string?> { ["PATH"] = "C:\\other", ["LOCALAPPDATA"] = "L" },
            [installed],
            isWindows: true);

        // Act
        string? path = locator.Locate();

        // Assert
        Assert.Equal(installed, path);
    }

    [Fact]
    public void Locate_ReturnsTheHomeLocalBinInstall_WhenUnityIsNotOnThePathOnMacOrLinux()
    {
        // Arrange
        string installed = Path.Combine(Home, ".local", "bin", "unity");
        UnityExecutableLocator locator = CreateLocator(
            new Dictionary<string, string?> { ["PATH"] = "/usr/sbin:/sbin" },
            [installed],
            isWindows: false);

        // Act
        string? path = locator.Locate();

        // Assert
        Assert.Equal(installed, path);
    }

    [Fact]
    public void Locate_ReturnsNull_WhenUnityIsNotInstalled()
    {
        // Arrange
        UnityExecutableLocator locator = CreateLocator(new Dictionary<string, string?>(), [], isWindows: true);

        // Act
        string? path = locator.Locate();

        // Assert
        Assert.Null(path);
    }

    private static UnityExecutableLocator CreateLocator(Dictionary<string, string?> environment, IReadOnlyCollection<string> existingFiles, bool isWindows)
    {
        return new UnityExecutableLocator(
            name => environment.GetValueOrDefault(name),
            existingFiles.Contains,
            isWindows,
            Home);
    }
}
