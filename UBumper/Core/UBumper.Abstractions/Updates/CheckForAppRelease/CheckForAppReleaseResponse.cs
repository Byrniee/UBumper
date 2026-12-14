namespace UBumper.Abstractions.Updates.CheckForAppRelease;

/// <summary>
/// Whether a newer release of U-Bumper is available.
/// </summary>
/// <param name="Release">The newer release; <see langword="null"/> when U-Bumper is up to date or the check is turned off.</param>
/// <param name="ShouldNotify">Whether the user has not yet been shown a notification about this release.</param>
public sealed record CheckForAppReleaseResponse(AvailableAppRelease? Release, bool ShouldNotify);
