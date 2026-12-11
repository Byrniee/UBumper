using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using UBumper.Platform.Shell;

namespace UBumper.Platform.Tests.Shell;

public sealed class SystemFolderLauncherTests
{
    [Theory]
    [InlineData("")]
    [InlineData("relative/folder")]
    public void Open_RefusesWithoutStartingAnything_WhenThePathIsNotAFullPath(string path)
    {
        // Arrange
        SystemFolderLauncher launcher = new(NullLogger<SystemFolderLauncher>.Instance);

        // Act
        bool opened = launcher.Open(path);

        // Assert
        Assert.False(opened);
    }

    [Fact]
    public void CreateStartInfo_PassesThePathAsOneArgument_WhenItHasSpaces()
    {
        // Arrange
        string path = Path.Combine(Path.GetTempPath(), "U Bumper data");

        // Act
        ProcessStartInfo startInfo = SystemFolderLauncher.CreateStartInfo(path);

        // Assert
        string expected = OperatingSystem.IsWindows() ? "explorer.exe" : OperatingSystem.IsMacOS() ? "open" : "xdg-open";
        Assert.Equal(expected, startInfo.FileName);
        Assert.Equal([path], startInfo.ArgumentList);
        Assert.False(startInfo.UseShellExecute);
    }
}
