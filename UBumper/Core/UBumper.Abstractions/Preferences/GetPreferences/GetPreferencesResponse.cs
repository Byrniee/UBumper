using UBumper.Domain.Preferences;

namespace UBumper.Abstractions.Preferences.GetPreferences;

/// <summary>
/// The user's settings.
/// </summary>
/// <param name="Preferences">The settings, or the defaults when none were saved.</param>
public sealed record GetPreferencesResponse(UserPreferences Preferences);
