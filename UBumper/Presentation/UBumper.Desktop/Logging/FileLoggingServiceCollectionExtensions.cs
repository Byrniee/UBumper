using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;
using UBumper.Abstractions.Platform;

namespace UBumper.Desktop.Logging;

/// <summary>
/// Sends the app's logging to rolling files in a <c>logs</c> folder inside the data folder, through Serilog.
/// </summary>
internal static class FileLoggingServiceCollectionExtensions
{
    /// <summary>
    /// The name of the folder, inside the data folder, that holds the log files.
    /// </summary>
    internal const string FolderName = "logs";

    /// <summary>
    /// The file name pattern: Serilog puts the date before the extension, as in <c>ubumper-20261218.log</c>.
    /// </summary>
    internal const string FileName = "ubumper-.log";

    /// <summary>
    /// How many daily files are kept.
    /// </summary>
    internal const int RetainedFileCount = 14;

    /// <summary>
    /// The size at which a day's file rolls over to a new one, so a runaway loop cannot fill the disk.
    /// </summary>
    internal const long FileSizeLimitBytes = 10 * 1024 * 1024;

    private const string OutputTemplate = "[{Timestamp:HH:mm:ss.fff} [{Level}] {SourceContext}] {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Replaces the host's default logging providers with Serilog writing to the data folder's <c>logs</c> folder.
    /// Information and above is kept; framework categories only from Warning.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddFileLogging(this IServiceCollection services)
    {
        services.AddSerilog((provider, configuration) => configuration
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                LogFilePath(provider.GetRequiredService<IDataFolder>()),
                outputTemplate: OutputTemplate,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: RetainedFileCount,
                fileSizeLimitBytes: FileSizeLimitBytes,
                rollOnFileSizeLimit: true));

        return services;
    }

    /// <summary>
    /// Works out the log file path pattern for a data folder.
    /// </summary>
    /// <param name="dataFolder">The data folder.</param>
    /// <returns>The path pattern Serilog rolls from.</returns>
    internal static string LogFilePath(IDataFolder dataFolder)
    {
        ArgumentNullException.ThrowIfNull(dataFolder);

        return Path.Combine(dataFolder.Path, FolderName, FileName);
    }
}
