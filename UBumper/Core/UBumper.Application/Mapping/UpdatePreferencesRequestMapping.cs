using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Domain.Preferences;

namespace UBumper.Application.Mapping;

/// <summary>
/// Maps <see cref="UpdatePreferencesRequest"/> to <see cref="UserPreferences"/>.
/// </summary>
internal static class UpdatePreferencesRequestMapping
{
    /// <summary>
    /// Maps the requested settings.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The settings.</returns>
    public static UserPreferences MapToUserPreferences(this UpdatePreferencesRequest request)
    {
        return new UserPreferences(
            request.PollInterval,
            request.RemoveOldEditors,
            request.DefaultUpgradeMode,
            request.StartAtLogin,
            request.NotifyAboutMinorReleases)
        {
            NotifyAboutAppReleases = request.NotifyAboutAppReleases,
            Theme = request.Theme,
            AccentColour = request.AccentColour,
        };
    }
}
