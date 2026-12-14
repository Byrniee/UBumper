namespace UBumper.Domain.AppReleases;

/// <summary>
/// A published release of U-Bumper.
/// </summary>
/// <param name="Version">The release's version.</param>
/// <param name="Notes">What changed, as Markdown; empty when the release has no notes.</param>
/// <param name="Page">The web page to download it from.</param>
/// <param name="PublishedAt">When it was published, if known.</param>
public sealed record AppRelease(AppVersion Version, string Notes, Uri Page, DateTimeOffset? PublishedAt);
