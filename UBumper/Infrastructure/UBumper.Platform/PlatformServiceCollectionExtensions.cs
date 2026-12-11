using Microsoft.Extensions.DependencyInjection;
using UBumper.Abstractions.Platform;
using UBumper.Domain.Startup;
using UBumper.Platform.Browser;
using UBumper.Platform.Shell;
using UBumper.Platform.Startup;

namespace UBumper.Platform;

/// <summary>
/// Registers the platform integration services with the dependency injection container.
/// </summary>
public static class PlatformServiceCollectionExtensions
{
    /// <summary>
    /// Adds the platform integration services: <see cref="IUrlLauncher"/>, <see cref="IFolderLauncher"/> and the
    /// current operating system's <see cref="IStartAtLoginEntry"/>.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddPlatform(this IServiceCollection services)
    {
        services.AddSingleton<IUrlLauncher, SystemUrlLauncher>();
        services.AddSingleton<IFolderLauncher, SystemFolderLauncher>();
        services.AddSingleton(_ => StartAtLoginOptions.ForCurrentUser());
        services.AddSingleton<IStartAtLoginEntry>(provider =>
        {
            StartAtLoginOptions options = provider.GetRequiredService<StartAtLoginOptions>();
            if (OperatingSystem.IsWindows())
            {
                return new WindowsRunKeyEntry(options);
            }

            return OperatingSystem.IsMacOS() ? new MacLaunchAgentEntry(options) : new LinuxAutostartEntry(options);
        });
        return services;
    }
}
