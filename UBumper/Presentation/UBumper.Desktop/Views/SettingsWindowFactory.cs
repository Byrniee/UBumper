using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Views;

/// <summary>
/// Creates <see cref="SettingsWindow"/> instances.
/// </summary>
internal sealed class SettingsWindowFactory : ISettingsWindowFactory
{
    /// <inheritdoc />
    public ISettingsWindow Create(SettingsViewModel viewModel)
    {
        return new SettingsWindow(viewModel);
    }
}
