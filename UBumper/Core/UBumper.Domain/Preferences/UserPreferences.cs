namespace UBumper.Domain.Preferences;

/// <summary>
/// The user's settings.
/// </summary>
/// <param name="PollInterval">How often to check for new releases.</param>
/// <param name="RemoveOldEditors">Whether to uninstall the old editor once no registered project uses it.</param>
/// <param name="DefaultUpgradeMode">The upgrade mode selected by default when moving projects.</param>
/// <param name="StartAtLogin">Whether U-Bumper starts when the user logs in.</param>
/// <param name="NotifyAboutMinorReleases">Whether to show a notice when a new minor release comes out.</param>
public sealed record UserPreferences(
    TimeSpan PollInterval,
    bool RemoveOldEditors,
    UpgradeMode DefaultUpgradeMode,
    bool StartAtLogin,
    bool NotifyAboutMinorReleases)
{
    /// <summary>
    /// The shortest poll interval allowed.
    /// </summary>
    public static readonly TimeSpan MinimumPollInterval = TimeSpan.FromHours(1);

    /// <summary>
    /// The longest poll interval allowed.
    /// </summary>
    public static readonly TimeSpan MaximumPollInterval = TimeSpan.FromDays(7);

    /// <summary>
    /// The poll interval used until the user changes it.
    /// </summary>
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromHours(6);

    /// <summary>
    /// Gets the settings used until the user changes them: check every 6 hours, remove old editors, Quick
    /// upgrades, do not start at login, and notify about minor releases.
    /// </summary>
    public static UserPreferences Default { get; } = new(
        DefaultPollInterval,
        RemoveOldEditors: true,
        DefaultUpgradeMode: UpgradeMode.Quick,
        StartAtLogin: false,
        NotifyAboutMinorReleases: true);

    /// <summary>
    /// Gets whether a poll interval lies within <see cref="MinimumPollInterval"/> and <see cref="MaximumPollInterval"/>.
    /// </summary>
    /// <param name="interval">The interval to check.</param>
    /// <returns><see langword="true"/> when the interval is allowed.</returns>
    public static bool IsValidPollInterval(TimeSpan interval)
    {
        return interval >= MinimumPollInterval && interval <= MaximumPollInterval;
    }
}
