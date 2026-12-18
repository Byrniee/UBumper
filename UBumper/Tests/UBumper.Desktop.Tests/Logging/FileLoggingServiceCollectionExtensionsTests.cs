using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using UBumper.Abstractions.Platform;
using UBumper.Desktop.Logging;

namespace UBumper.Desktop.Tests.Logging;

public sealed class FileLoggingServiceCollectionExtensionsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ubumper-logging-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void AddFileLogging_WritesToTheLogsFolder_WhenSomethingIsLogged()
    {
        // Arrange
        Mock<IDataFolder> dataFolder = new();
        dataFolder.Setup(folder => folder.Path).Returns(_folder);
        ServiceCollection services = new();
        services.AddSingleton(dataFolder.Object);
        services.AddFileLogging();

        // Act
        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            ILogger logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("UBumper.Tests");
            logger.LogWarning("Could not uninstall Unity {Version}", "6000.7.0f1");
            logger.LogDebug("Below the minimum level");
        }

        // Assert
        string file = Assert.Single(Directory.GetFiles(Path.Combine(_folder, FileLoggingServiceCollectionExtensions.FolderName), "ubumper-*.log"));
        string text = File.ReadAllText(file);
        Assert.Contains("[Warning] UBumper.Tests] Could not uninstall Unity 6000.7.0f1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Below the minimum level", text, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
