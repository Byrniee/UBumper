using UBumper.Domain.AppReleases;

namespace UBumper.Abstractions.Updates.MarkAppReleaseNotified;

/// <summary>
/// Records that the user has been shown a notification about a release of U-Bumper.
/// </summary>
/// <param name="Version">The release's version.</param>
public sealed record MarkAppReleaseNotifiedRequest(AppVersion Version);
