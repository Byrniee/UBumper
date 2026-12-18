using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UBumper.Abstractions.Platform;
using UBumper.Application;
using UBumper.Desktop.Logging;
using UBumper.Domain.AppReleases;
using UBumper.GitHub;
using UBumper.Persistence;
using UBumper.Platform;
using UBumper.Scheduling;
using UBumper.UnityCli;

namespace UBumper.Desktop;

/// <summary>
/// Entry point and composition root for U-Bumper.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Starts the host and the tray application. A second copy exits at once.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>The process exit code.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        builder.Services
            .AddFileLogging()
            .AddApplication()
            .AddUnityCli()
            .AddGitHub()
            .AddPersistence()
            .AddPlatform()
            .AddScheduling()
            .AddDesktop();

        using IHost host = builder.Build();
        if (!host.Services.GetRequiredService<ISingleInstanceGuard>().TryAcquire())
        {
            return 0;
        }

        ILogger logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(Program).FullName!);
        LogCrashes(logger);
        logger.LogInformation(
            "U-Bumper {Version} starting on {OperatingSystem}",
            host.Services.GetRequiredService<IRunningAppVersion>().Version?.ToString() ?? "(unknown version)",
            RuntimeInformation.OSDescription);

        // The background checks report to the UI thread, so they start once Avalonia is set up. They start on the
        // thread pool: waiting for them on the UI thread would deadlock on its synchronisation context.
        Task started = Task.CompletedTask;
        int exitCode = BuildAvaloniaApp(host.Services)
            .AfterSetup(_ =>
            {
                Dispatcher.UIThread.UnhandledException += (_, e) => logger.LogCritical(e.Exception, "Unhandled exception on the UI thread");
                started = Task.Run(() => host.StartAsync());
            })
            .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);

        started.GetAwaiter().GetResult();
        host.StopAsync().GetAwaiter().GetResult();
        logger.LogInformation("U-Bumper stopped with exit code {ExitCode}", exitCode);
        return exitCode;
    }

    /// <summary>
    /// Builds the Avalonia application. Also used by the XAML previewer.
    /// </summary>
    /// <returns>The configured application builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return BuildAvaloniaApp(new ServiceCollection().BuildServiceProvider());
    }

    private static AppBuilder BuildAvaloniaApp(IServiceProvider services)
    {
        return AppBuilder.Configure(() => new App(services))
            .UsePlatformDetect()
            .With(new MacOSPlatformOptions { ShowInDock = false })
            .LogToTrace();
    }

    private static void LogCrashes(ILogger logger)
    {
        // The file sink writes each event straight through, so the last entry reaches the disk before the process ends.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception; U-Bumper is closing");
        TaskScheduler.UnobservedTaskException += (_, e) =>
            logger.LogError(e.Exception, "A background task failed and nothing observed it");
    }
}
