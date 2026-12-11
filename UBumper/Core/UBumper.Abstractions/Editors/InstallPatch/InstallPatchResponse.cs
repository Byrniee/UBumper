using UBumper.Domain.Versions;

namespace UBumper.Abstractions.Editors.InstallPatch;

/// <summary>
/// The result of installing a patch release.
/// </summary>
/// <param name="Target">The patch release.</param>
/// <param name="Outcome">Whether it was installed now or was there already.</param>
/// <param name="UpgradedFrom">The installed editor whose modules were carried over, or <see langword="null"/> when none was.</param>
public sealed record InstallPatchResponse(EditorVersion Target, InstallPatchOutcome Outcome, EditorVersion? UpgradedFrom);
