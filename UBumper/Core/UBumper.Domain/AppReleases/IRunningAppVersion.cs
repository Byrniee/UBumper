namespace UBumper.Domain.AppReleases;

/// <summary>
/// The version of U-Bumper that is running.
/// </summary>
public interface IRunningAppVersion
{
    /// <summary>
    /// Gets the version, or <see langword="null"/> when it cannot be told.
    /// </summary>
    AppVersion? Version { get; }
}
