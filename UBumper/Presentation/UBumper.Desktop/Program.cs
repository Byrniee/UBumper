using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UBumper.Application;
using UBumper.Persistence;
using UBumper.Platform;
using UBumper.UnityCli;

namespace UBumper.Desktop;

/// <summary>
/// Entry point and composition root for U-Bumper.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Starts the host and the tray application.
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
            .AddPersistence()
            .AddPlatform();

        using IHost host = builder.Build();
        host.Start();

        int exitCode = BuildAvaloniaApp(host.Services)
            .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);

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
