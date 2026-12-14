using UBumper.Domain.Preferences;
using UBumper.Persistence.Json;

namespace UBumper.Persistence.Mapping;

/// <summary>
/// Maps <see cref="UserPreferences"/> to <see cref="UserPreferencesDocument"/>.
/// </summary>
internal static class UserPreferencesMapping
{
    /// <summary>
    /// Maps settings for storing.
    /// </summary>
    /// <param name="preferences">The settings.</param>
    /// <returns>The document to store.</returns>
    public static UserPreferencesDocument MapToUserPreferencesDocument(this UserPreferences preferences)
    {
        return new UserPreferencesDocument
        {
            PollInterval = preferences.PollInterval,
            RemoveOldEditors = preferences.RemoveOldEditors,
            DefaultUpgradeMode = preferences.DefaultUpgradeMode.ToString(),
            StartAtLogin = preferences.StartAtLogin,
            NotifyAboutMinorReleases = preferences.NotifyAboutMinorReleases,
            NotifyAboutAppReleases = preferences.NotifyAboutAppReleases,
            Theme = preferences.Theme.ToString(),
            AccentColour = preferences.AccentColour,
        };
    }
}
