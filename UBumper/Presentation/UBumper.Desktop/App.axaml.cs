using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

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
            TrayIcon.SetIcons(this, new TrayIcons { CreateTrayIcon(desktop) });
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static TrayIcon CreateTrayIcon(IClassicDesktopStyleApplicationLifetime desktop)
    {
        NativeMenuItem status = new NativeMenuItem("U-Bumper: no checks yet") { IsEnabled = false };

        NativeMenuItem quit = new NativeMenuItem("Quit");
        quit.Click += (_, _) => desktop.Shutdown();

        NativeMenu menu = new NativeMenu();
        menu.Items.Add(status);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(quit);

        using Stream iconStream = AssetLoader.Open(new Uri("avares://UBumper/Assets/tray.png"));

        return new TrayIcon
        {
            Icon = new WindowIcon(iconStream),
            ToolTipText = "U-Bumper",
            Menu = menu,
            IsVisible = true,
        };
    }
}
