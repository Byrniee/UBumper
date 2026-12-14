using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Domain.AppReleases;

namespace UBumper.Application.Mapping;

/// <summary>
/// Maps <see cref="AppRelease"/>.
/// </summary>
internal static class AppReleaseMapping
{
    /// <summary>
    /// Maps a release newer than the running version.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <param name="currentVersion">The running version.</param>
    /// <returns>The release to offer.</returns>
    public static AvailableAppRelease MapToAvailableAppRelease(this AppRelease release, AppVersion currentVersion)
    {
        return new AvailableAppRelease(release.Version, currentVersion, release.Notes, release.Page, release.PublishedAt);
    }
}
