using UBumper.Abstractions.Updates.CheckForUpdates;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// Creates the Update window's view model.
/// </summary>
internal interface IUpdateViewModelFactory
{
    /// <summary>
    /// Creates a view model for an update.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <returns>The view model.</returns>
    UpdateViewModel Create(PatchUpdate update);
}
