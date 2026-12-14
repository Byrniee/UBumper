using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Results;
using UBumper.GitHub.Json;
using UBumper.GitHub.Mapping;

namespace UBumper.GitHub.Releases;

/// <summary>
/// Reads U-Bumper's newest release from GitHub. The <c>releases/latest</c> endpoint leaves out drafts and
/// pre-releases.
/// </summary>
internal sealed class GitHubAppReleaseSource : IAppReleaseSource
{
    internal static readonly Uri LatestRelease = new("https://api.github.com/repos/Byrniee/UBumper/releases/latest");

    private readonly HttpClient _client;
    private readonly ILogger<GitHubAppReleaseSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GitHubAppReleaseSource"/> class.
    /// </summary>
    /// <param name="client">Sends the requests.</param>
    /// <param name="logger">Logs failures.</param>
    public GitHubAppReleaseSource(HttpClient client, ILogger<GitHubAppReleaseSource> logger)
    {
        _client = client;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<OperationResult<AppRelease>> GetLatestAsync(CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, LatestRelease);

            // GitHub rejects requests without a User-Agent. It carries nothing about the user.
            request.Headers.UserAgent.ParseAdd("U-Bumper");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using HttpResponseMessage response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Fail($"GitHub answered {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            GitHubReleaseDto? dto = await response.Content
                .ReadFromJsonAsync(GitHubJsonContext.Default.GitHubReleaseDto, cancellationToken)
                .ConfigureAwait(false);
            AppRelease? release = dto?.MapToAppRelease();
            return release is null
                ? Fail("GitHub's latest release could not be understood.")
                : OperationResult<AppRelease>.Success(release);
        }
        catch (HttpRequestException exception)
        {
            return Fail(exception.Message);
        }
        catch (JsonException exception)
        {
            return Fail(exception.Message);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The client's time limit.
            return Fail(exception.Message);
        }
    }

    private OperationResult<AppRelease> Fail(string message)
    {
        _logger.LogInformation("Could not look for a newer U-Bumper: {Message}", message);
        return OperationResult<AppRelease>.Failure(new OperationError(ErrorKind.Failed, message));
    }
}
