using UBumper.Domain.AppReleases;
using UBumper.GitHub.Json;

namespace UBumper.GitHub.Mapping;

/// <summary>
/// Maps <see cref="GitHubReleaseDto"/>.
/// </summary>
internal static class GitHubReleaseDtoMapping
{
    /// <summary>
    /// Maps a release, if it has a version tag and an https page.
    /// </summary>
    /// <param name="dto">The response.</param>
    /// <returns>The release, or <see langword="null"/> when the response lacks what is needed.</returns>
    public static AppRelease? MapToAppRelease(this GitHubReleaseDto dto)
    {
        if (!AppVersion.TryParse(dto.TagName, out AppVersion? version)
            || !Uri.TryCreate(dto.HtmlUrl, UriKind.Absolute, out Uri? page)
            || page.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        return new AppRelease(version, dto.Body ?? string.Empty, page, dto.PublishedAt);
    }
}
