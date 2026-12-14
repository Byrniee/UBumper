using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Desktop.ViewModels.Settings;
using UBumper.Domain.Preferences;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps the Settings window's form to the request that saves it.
/// </summary>
internal static class SettingsViewModelMapping
{
    /// <summary>
    /// Maps the form's values to a save request.
    /// </summary>
    /// <param name="settings">The form.</param>
    /// <returns>The request.</returns>
    public static UpdatePreferencesRequest MapToUpdatePreferencesRequest(this SettingsViewModel settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new UpdatePreferencesRequest(
            settings.SelectedPollInterval?.Interval ?? UserPreferences.DefaultPollInterval,
            settings.RemoveOldEditors,
            (UpgradeMode)settings.UpgradeModeIndex,
            settings.StartAtLogin,
            settings.NotifyAboutMinorReleases)
        {
            NotifyAboutAppReleases = settings.NotifyAboutAppReleases,
            Theme = settings.SelectedTheme,
            AccentColour = settings.SelectedAccent?.Hex ?? UserPreferences.DefaultAccentColour,
        };
    }
}
