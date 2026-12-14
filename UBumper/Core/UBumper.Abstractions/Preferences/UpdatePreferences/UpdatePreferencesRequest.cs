using UBumper.Domain.Preferences;

namespace UBumper.Abstractions.Preferences.UpdatePreferences;

/// <summary>
/// Asks to replace the user's settings.
/// </summary>
/// <param name="PollInterval">How often to check for new releases: at least 1 hour, at most 7 days.</param>
/// <param name="RemoveOldEditors">Whether to uninstall the old editor once no registered project uses it.</param>
/// <param name="DefaultUpgradeMode">The upgrade mode selected by default when moving projects.</param>
/// <param name="StartAtLogin">Whether U-Bumper starts when the user logs in.</param>
/// <param name="NotifyAboutMinorReleases">Whether to show a notice when a new minor release comes out.</param>
public sealed record UpdatePreferencesRequest(
    TimeSpan PollInterval,
    bool RemoveOldEditors,
    UpgradeMode DefaultUpgradeMode,
    bool StartAtLogin,
    bool NotifyAboutMinorReleases)
{
    /// <summary>
    /// Gets or initializes a value indicating whether to look for, and tell the user about, new releases of U-Bumper.
    /// </summary>
    public bool NotifyAboutAppReleases { get; init; } = true;

    /// <summary>
    /// Gets the colour scheme of the windows.
    /// </summary>
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>
    /// Gets the accent colour, as <c>#RRGGBB</c>.
    /// </summary>
    public string AccentColour { get; init; } = UserPreferences.DefaultAccentColour;
}
