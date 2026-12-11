using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Notifications;
using UBumper.Domain.Releases;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="PatchUpdate"/> to what the popup and tray menu show.
/// </summary>
internal static class PatchUpdateMapping
{
    /// <summary>
    /// Maps an update to the popup's text.
    /// </summary>
    /// <param name="update">The update.</param>
    /// <returns>The popup's text.</returns>
    public static PatchNotification MapToPatchNotification(this PatchUpdate update)
    {
        int count = update.Projects.Count;
        string countText = count == 1
            ? $"1 of your projects uses {update.Line}"
            : $"{count} of your projects use {update.Line}";

        return new PatchNotification(
            update.Target,
            $"Unity {update.Target} is available",
            countText,
            ReleaseNotesPage.For(update.Target),
            count == 1 ? $"Unity {update.Target}: 1 project" : $"Unity {update.Target}: {count} projects");
    }
}
