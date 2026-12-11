using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.Services;

/// <summary>
/// Creates the Update window for a view model.
/// </summary>
internal interface IUpdateWindowFactory
{
    /// <summary>
    /// Creates a window, not yet shown, bound to a view model.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    /// <returns>The window.</returns>
    IUpdateWindow Create(UpdateViewModel viewModel);
}
