using UBumper.Domain.AppReleases;

namespace UBumper.Abstractions.Updates.CheckForAppRelease;

/// <summary>
/// A release of U-Bumper newer than the one running.
/// </summary>
/// <param name="Version">The release's version.</param>
/// <param name="CurrentVersion">The version that is running.</param>
/// <param name="Notes">What changed, as Markdown; may be empty.</param>
/// <param name="Page">The web page to download it from.</param>
/// <param name="PublishedAt">When it was published, if known.</param>
public sealed record AvailableAppRelease(
    AppVersion Version,
    AppVersion CurrentVersion,
    string Notes,
    Uri Page,
    DateTimeOffset? PublishedAt);
