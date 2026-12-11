using System.Globalization;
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
    /// How many project names are listed before <c>+N more</c>.
    /// </summary>
    internal const int ProjectNamesShown = 3;

    /// <summary>
    /// Maps a patch update to its popup text.
    /// </summary>
    /// <param name="update">The update.</param>
    /// <returns>The popup text.</returns>
    public static PatchNotification MapToPatchNotification(this PatchUpdate update)
    {
        int count = update.Projects.Count;
        string countText = count == 1
            ? $"1 project is on an older {update.Line} patch"
            : $"{count} projects are on an older {update.Line} patch";

        List<string> names = update.Projects.Take(ProjectNamesShown).Select(project => project.Title).ToList();
        if (count > ProjectNamesShown)
        {
            names.Add($"+{count - ProjectNamesShown} more");
        }

        string? releaseDate = update.Release.ReleaseDate is DateTimeOffset date
            ? "Released " + date.ToString("d MMM yyyy", CultureInfo.InvariantCulture)
            : null;

        return new PatchNotification(
            update.Target,
            $"Unity {update.Target} is out",
            $"{update.Line} line",
            countText,
            string.Join(", ", names),
            releaseDate,
            ReleaseNotesPage.For(update.Target),
            count == 1 ? $"Unity {update.Target}: 1 project" : $"Unity {update.Target}: {count} projects");
    }
}
