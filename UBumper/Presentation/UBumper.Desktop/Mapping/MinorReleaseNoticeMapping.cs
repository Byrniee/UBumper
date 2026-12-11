using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.Notifications;
using UBumper.Domain.Releases;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="MinorReleaseNotice"/> to what the popup and tray menu show.
/// </summary>
internal static class MinorReleaseNoticeMapping
{
    /// <summary>
    /// Maps a minor-release notice to its popup text.
    /// </summary>
    /// <param name="notice">The notice.</param>
    /// <returns>The popup text.</returns>
    public static MinorNotification MapToMinorNotification(this MinorReleaseNotice notice)
    {
        string detail = $"Your newest projects use {notice.NewestLineInUse}. Its latest release is {notice.Version}. "
            + "U-Bumper keeps projects on the latest patch of their line; moving to a new minor release is up to you.";
        return new MinorNotification(
            notice.Line,
            $"Unity {notice.Line} is available",
            detail,
            ReleaseNotesPage.For(notice.Version),
            $"Unity {notice.Line} is available");
    }
}
