using UBumper.Domain.Editors;
using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Editors.InstallPatch;

/// <summary>
/// Asks to install a patch release, carrying the modules of the installed editor in its line over.
/// </summary>
/// <param name="Target">The patch release to install.</param>
/// <param name="InstalledVersion">
/// The installed editor to upgrade from, or <see langword="null"/> to use the newest installed editor in the target's
/// line. When the line has no editor installed, the target is installed with no extra modules.
/// </param>
/// <param name="AcceptLicences">
/// Whether the user has accepted the licence terms of the modules to install. Set it only after they have.
/// </param>
/// <param name="Progress">Receives progress reports, if given.</param>
public sealed record InstallPatchRequest(
    EditorVersion Target,
    EditorVersion? InstalledVersion,
    bool AcceptLicences,
    IProgress<InstallProgress>? Progress);
