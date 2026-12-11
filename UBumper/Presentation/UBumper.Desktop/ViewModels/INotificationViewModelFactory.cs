using UBumper.Abstractions.Updates.CheckForUpdates;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// Creates popup view models with their services.
/// </summary>
internal interface INotificationViewModelFactory
{
    /// <summary>
    /// Creates the popup for a patch update.
    /// </summary>
    /// <param name="update">The update.</param>
    /// <returns>The popup.</returns>
    PatchNotificationViewModel CreatePatch(PatchUpdate update);

    /// <summary>
    /// Creates the popup for a minor-release notice.
    /// </summary>
    /// <param name="notice">The notice.</param>
    /// <returns>The popup.</returns>
    MinorNotificationViewModel CreateMinor(MinorReleaseNotice notice);
}
