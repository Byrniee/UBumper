using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Services;
using UBumper.Desktop.Tray;
using UBumper.Desktop.ViewModels;
using UBumper.Desktop.ViewModels.Main;
using UBumper.Desktop.ViewModels.Settings;
using UBumper.Desktop.ViewModels.UpdateFlow;
using UBumper.Desktop.Views;
using UBumper.Domain.AppReleases;

namespace UBumper.Desktop;

/// <summary>
/// Registers the tray app's view models, views and services.
/// </summary>
internal static class DesktopServiceCollectionExtensions
{
    /// <summary>
    /// Adds the tray view model (which hears the background checks), the popup queue, the presenters, the Update window and the Settings window.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddDesktop(this IServiceCollection services)
    {
        services.AddSingleton<IRunningAppVersion, AssemblyRunningAppVersion>();
        services.AddSingleton<NotificationQueue>();
        services.AddSingleton<INotificationViewModelFactory, NotificationViewModelFactory>();
        services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
        services.AddSingleton<IUpdateViewModelFactory, UpdateViewModelFactory>();
        services.AddSingleton<IMainViewModelFactory, MainViewModelFactory>();
        services.AddSingleton<IMainWindowFactory, MainWindowFactory>();
        services.AddSingleton<IMainWindowLauncher, MainWindowLauncher>();
        services.AddSingleton<IAppearance, AvaloniaAppearance>();
        services.AddSingleton<ISettingsViewModelFactory, SettingsViewModelFactory>();
        services.AddSingleton<ISettingsWindowFactory, SettingsWindowFactory>();
        services.AddSingleton<ISettingsLauncher, SettingsWindowLauncher>();
        services.AddSingleton<TrayViewModel>();
        services.AddSingleton<IUpdateCheckObserver, DispatchingUpdateCheckObserver>();
        services.AddSingleton<TrayIconPresenter>();
        services.AddSingleton<NotificationPresenter>();
        return services;
    }
}
