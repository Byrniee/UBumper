using UBumper.Domain.Versions;

namespace UBumper.Desktop.Notifications;

/// <summary>
/// What the popup shows for a new patch release.
/// </summary>
/// <param name="Target">The new patch release.</param>
/// <param name="Title">The heading, such as <c>Unity 6000.3.30f1 is out</c>.</param>
/// <param name="LineText">The release line, such as <c>6000.3 line</c>.</param>
/// <param name="ProjectCountText">How many projects are behind it.</param>
/// <param name="ProjectNames">The first few project names, then <c>+N more</c>.</param>
/// <param name="ReleaseDateText">When it was released, or <see langword="null"/> when unknown.</param>
/// <param name="ReleaseNotes">The release notes page.</param>
/// <param name="MenuHeader">The tray menu item that reopens the popup.</param>
internal sealed record PatchNotification(
    EditorVersion Target,
    string Title,
    string LineText,
    string ProjectCountText,
    string ProjectNames,
    string? ReleaseDateText,
    Uri ReleaseNotes,
    string MenuHeader);
