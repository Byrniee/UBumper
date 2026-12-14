using System.Diagnostics.CodeAnalysis;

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
    /// The accent colour U-Bumper starts with: a teal dark enough for white text on it.
    /// </summary>
    public const string DefaultAccentColour = "#1F7A69";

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
    /// Gets or initializes a value indicating whether U-Bumper looks for, and tells the user about, new releases of
    /// itself. On unless turned off.
    /// </summary>
    public bool NotifyAboutAppReleases { get; init; } = true;

    /// <summary>
    /// Gets the colour scheme of the windows. Follows the operating system unless set.
    /// </summary>
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>
    /// Gets the accent colour of buttons, selections and links, as <c>#RRGGBB</c>.
    /// </summary>
    public string AccentColour { get; init; } = DefaultAccentColour;

    /// <summary>
    /// Gets whether a text is an accent colour U-Bumper can use: <c>#</c> followed by six hexadecimal digits.
    /// </summary>
    /// <param name="colour">The text to check.</param>
    /// <returns><see langword="true"/> when the text is a <c>#RRGGBB</c> colour.</returns>
    public static bool IsValidAccentColour([NotNullWhen(true)] string? colour)
    {
        return colour is { Length: 7 } && colour[0] == '#' && colour[1..].All(char.IsAsciiHexDigit);
    }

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
