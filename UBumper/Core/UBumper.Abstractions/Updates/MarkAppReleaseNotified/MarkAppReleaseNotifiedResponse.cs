using UBumper.Domain.AppReleases;

namespace UBumper.Abstractions.Updates.MarkAppReleaseNotified;

/// <summary>
/// The release that was recorded.
/// </summary>
/// <param name="Version">The release's version.</param>
public sealed record MarkAppReleaseNotifiedResponse(AppVersion Version);
