using UBumper.Domain.Versions;

namespace UBumper.Desktop.Notifications;

/// <summary>
/// What the popup shows for a new minor release.
/// </summary>
/// <param name="Line">The new release line.</param>
/// <param name="Title">The heading, such as <c>Unity 6000.8 is available</c>.</param>
/// <param name="Detail">The text under the heading.</param>
/// <param name="ReleaseNotes">The release notes page of its newest final release.</param>
/// <param name="MenuHeader">The tray menu item that reopens the popup.</param>
internal sealed record MinorNotification(ReleaseLine Line, string Title, string Detail, Uri ReleaseNotes, string MenuHeader);
