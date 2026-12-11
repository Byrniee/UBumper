using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Updates.Monitoring;
using UBumper.Desktop.Services;
using UBumper.Desktop.Tray;
using UBumper.Desktop.ViewModels;
using UBumper.Desktop.ViewModels.UpdateFlow;
using UBumper.Desktop.Views;

namespace UBumper.Desktop;

/// <summary>
/// Registers the tray app's view models, views and services.
/// </summary>
internal static class DesktopServiceCollectionExtensions
{
    /// <summary>
    /// Adds the tray view model (which hears the background checks), the popup queue, the presenters and the Update window.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddDesktop(this IServiceCollection services)
    {
        services.AddSingleton<NotificationQueue>();
        services.AddSingleton<INotificationViewModelFactory, NotificationViewModelFactory>();
        services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
        services.AddSingleton<IUpdateViewModelFactory, UpdateViewModelFactory>();
        services.AddSingleton<IUpdateWindowFactory, UpdateWindowFactory>();
        services.AddSingleton<IUpdateFlowLauncher, UpdateWindowLauncher>();
        services.AddSingleton<TrayViewModel>();
        services.AddSingleton<IUpdateCheckObserver, DispatchingUpdateCheckObserver>();
        services.AddSingleton<TrayIconPresenter>();
        services.AddSingleton<NotificationPresenter>();
        return services;
    }
}
