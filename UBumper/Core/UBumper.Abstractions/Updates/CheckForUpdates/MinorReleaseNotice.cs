using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Updates.CheckForUpdates;

/// <summary>
/// A final minor release newer than every minor release of the same major that registered projects use.
/// U-Bumper announces it but does not offer to move projects to it.
/// </summary>
/// <param name="Line">The new release line, such as <c>6000.8</c>.</param>
/// <param name="Version">The newest final release in that line.</param>
/// <param name="NewestLineInUse">The newest line of the same major that a project uses.</param>
public sealed record MinorReleaseNotice(ReleaseLine Line, EditorVersion Version, ReleaseLine NewestLineInUse);
