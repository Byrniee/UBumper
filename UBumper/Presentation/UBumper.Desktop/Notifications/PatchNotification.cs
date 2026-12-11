using UBumper.Domain.Versions;

namespace UBumper.Desktop.Notifications;

/// <summary>
/// What the popup shows for a new patch release.
/// </summary>
/// <param name="Target">The new patch release.</param>
/// <param name="Title">The heading, such as <c>Unity 6000.3.30f1 is available</c>.</param>
/// <param name="ProjectCountText">How many projects use its line, such as <c>4 of your projects use 6000.3</c>.</param>
/// <param name="ReleaseNotes">The release notes page.</param>
/// <param name="MenuHeader">The tray menu item that opens the update.</param>
internal sealed record PatchNotification(
    EditorVersion Target,
    string Title,
    string ProjectCountText,
    Uri ReleaseNotes,
    string MenuHeader);
