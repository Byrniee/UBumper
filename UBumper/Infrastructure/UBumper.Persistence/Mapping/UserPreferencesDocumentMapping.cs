using UBumper.Domain.Preferences;
using UBumper.Persistence.Json;

namespace UBumper.Persistence.Mapping;

/// <summary>
/// Maps <see cref="UserPreferencesDocument"/> to <see cref="UserPreferences"/>.
/// </summary>
internal static class UserPreferencesDocumentMapping
{
    /// <summary>
    /// Maps stored settings. A missing field, an unknown upgrade mode or a poll interval outside the allowed range
    /// takes the default value.
    /// </summary>
    /// <param name="document">The stored settings.</param>
    /// <returns>The settings.</returns>
    public static UserPreferences MapToUserPreferences(this UserPreferencesDocument document)
    {
        UserPreferences defaults = UserPreferences.Default;
        TimeSpan pollInterval = document.PollInterval is TimeSpan interval && UserPreferences.IsValidPollInterval(interval)
            ? interval
            : defaults.PollInterval;
        UpgradeMode mode = Enum.GetValues<UpgradeMode>()
            .Where(value => string.Equals(value.ToString(), document.DefaultUpgradeMode, StringComparison.OrdinalIgnoreCase))
            .DefaultIfEmpty(defaults.DefaultUpgradeMode)
            .First();
        AppTheme theme = Enum.GetValues<AppTheme>()
            .Where(value => string.Equals(value.ToString(), document.Theme, StringComparison.OrdinalIgnoreCase))
            .DefaultIfEmpty(defaults.Theme)
            .First();

        return new UserPreferences(
            pollInterval,
            document.RemoveOldEditors ?? defaults.RemoveOldEditors,
            mode,
            document.StartAtLogin ?? defaults.StartAtLogin,
            document.NotifyAboutMinorReleases ?? defaults.NotifyAboutMinorReleases)
        {
            NotifyAboutAppReleases = document.NotifyAboutAppReleases ?? defaults.NotifyAboutAppReleases,
            Theme = theme,
            AccentColour = UserPreferences.IsValidAccentColour(document.AccentColour) ? document.AccentColour.ToUpperInvariant() : defaults.AccentColour,
        };
    }
}
