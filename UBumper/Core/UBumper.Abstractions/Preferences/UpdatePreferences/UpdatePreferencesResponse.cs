using UBumper.Domain.Preferences;

namespace UBumper.Abstractions.Preferences.UpdatePreferences;

/// <summary>
/// The settings as saved.
/// </summary>
/// <param name="Preferences">The saved settings.</param>
public sealed record UpdatePreferencesResponse(UserPreferences Preferences);
