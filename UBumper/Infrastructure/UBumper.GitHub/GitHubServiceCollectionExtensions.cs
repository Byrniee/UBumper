using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UBumper.Domain.AppReleases;
using UBumper.GitHub.Releases;

namespace UBumper.GitHub;

/// <summary>
/// Registers what reads from GitHub.
/// </summary>
public static class GitHubServiceCollectionExtensions
{
    /// <summary>
    /// Adds the source of U-Bumper's releases.
    /// </summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddGitHub(this IServiceCollection services)
    {
        services.AddSingleton<IAppReleaseSource>(provider =>
        {
            // One client for the life of the app; pooled connections are renewed so DNS changes are picked up.
            HttpClient client = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15) })
            {
                Timeout = TimeSpan.FromSeconds(20),
            };
            return new GitHubAppReleaseSource(client, provider.GetRequiredService<ILogger<GitHubAppReleaseSource>>());
        });
        return services;
    }
}
