using UBumper.Domain.Results;

namespace UBumper.Domain.Preferences;

/// <summary>
/// Loads and saves the user's settings.
/// </summary>
public interface IPreferencesStore
{
    /// <summary>
    /// Loads the settings. When nothing has been saved yet, or what was saved cannot be read, returns
    /// <see cref="UserPreferences.Default"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The settings, or the failure when the store cannot be reached at all.</returns>
    Task<OperationResult<UserPreferences>> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves the settings, replacing what was saved before.
    /// </summary>
    /// <param name="preferences">The settings to save.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success, or the failure.</returns>
    Task<OperationResult> SaveAsync(UserPreferences preferences, CancellationToken cancellationToken);
}
