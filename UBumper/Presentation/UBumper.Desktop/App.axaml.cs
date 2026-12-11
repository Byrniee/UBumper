using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using UBumper.Desktop.Tray;
using UBumper.Desktop.ViewModels;
using UBumper.Desktop.Views;

namespace UBumper.Desktop;

/// <summary>
/// The tray-only Avalonia application. It has no main window; everything starts from the tray icon.
/// </summary>
internal sealed partial class App : Avalonia.Application
{
    private readonly IServiceProvider _services;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class.
    /// </summary>
    /// <param name="services">The application's service provider.</param>
    public App(IServiceProvider services)
    {
        _services = services;
    }

    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            TrayViewModel? tray = _services.GetService<TrayViewModel>();
            if (tray is not null)
            {
                TrayIconPresenter trayIcon = _services.GetRequiredService<TrayIconPresenter>();
                NotificationPresenter popups = _services.GetRequiredService<NotificationPresenter>();
                tray.QuitRequested += (_, _) => desktop.Shutdown();

                // Close the popup and remove the icon while the UI thread still runs.
                desktop.Exit += (_, _) =>
                {
                    popups.Dispose();
                    trayIcon.Dispose();
                };
                trayIcon.Start(this);
                popups.Start();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
