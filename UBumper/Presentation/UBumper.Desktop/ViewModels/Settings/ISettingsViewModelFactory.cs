namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// Creates <see cref="SettingsViewModel"/> instances.
/// </summary>
internal interface ISettingsViewModelFactory
{
    /// <summary>
    /// Creates a view model, not yet loaded.
    /// </summary>
    /// <returns>The view model.</returns>
    SettingsViewModel Create();
}
