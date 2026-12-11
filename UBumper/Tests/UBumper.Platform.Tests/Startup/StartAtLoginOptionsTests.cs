using UBumper.Domain.Results;
using UBumper.Platform.Startup;
using UBumper.Platform.Tests.TestSupport;

namespace UBumper.Platform.Tests.Startup;

public sealed class StartAtLoginOptionsTests
{
    [Fact]
    public void GetExecutablePath_ReturnsTheFullPath_WhenTheExecutableIsKnown()
    {
        // Arrange
        using TempDirectory folder = new();
        StartAtLoginOptions options = Options.For(folder, Options.Executable());

        // Act
        OperationResult<string> result = options.GetExecutablePath();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(Options.Executable(), result.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UBumper.exe")]
    public void GetExecutablePath_Fails_WhenTheExecutableIsUnknownOrRelative(string? path)
    {
        // Arrange
        using TempDirectory folder = new();
        StartAtLoginOptions options = Options.For(folder, path);

        // Act
        OperationResult<string> result = options.GetExecutablePath();

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Failed, result.Error.Kind);
    }

    [Fact]
    public void GetExecutablePath_Fails_WhenRunningThroughDotnet()
    {
        // Arrange
        using TempDirectory folder = new();
        StartAtLoginOptions options = Options.For(folder, Options.Executable("dotnet"));

        // Act
        OperationResult<string> result = options.GetExecutablePath();

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("dotnet", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveAutostartDirectory_UsesXdgConfigHome_WhenItIsAFullPath()
    {
        // Arrange
        using TempDirectory folder = new();
        string configHome = folder.Combine("config");

        // Act
        string directory = StartAtLoginOptions.ResolveAutostartDirectory(name => name == "XDG_CONFIG_HOME" ? configHome : null, folder.Combine("home"));

        // Assert
        Assert.Equal(Path.Combine(configHome, "autostart"), directory);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/config")]
    public void ResolveAutostartDirectory_FallsBackToDotConfig_WhenXdgConfigHomeIsUnsetOrRelative(string? configHome)
    {
        // Arrange
        using TempDirectory folder = new();
        string home = folder.Combine("home");

        // Act
        string directory = StartAtLoginOptions.ResolveAutostartDirectory(_ => configHome, home);

        // Assert
        Assert.Equal(Path.Combine(home, ".config", "autostart"), directory);
    }
}
