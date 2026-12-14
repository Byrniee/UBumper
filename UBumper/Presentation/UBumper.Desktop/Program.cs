using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UBumper.Abstractions.Platform;
using UBumper.Application;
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

        // The background checks report to the UI thread, so they start once Avalonia is set up. They start on the
        // thread pool: waiting for them on the UI thread would deadlock on its synchronisation context.
        Task started = Task.CompletedTask;
        int exitCode = BuildAvaloniaApp(host.Services)
            .AfterSetup(_ => started = Task.Run(() => host.StartAsync()))
            .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);

        started.GetAwaiter().GetResult();
        host.StopAsync().GetAwaiter().GetResult();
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
}
