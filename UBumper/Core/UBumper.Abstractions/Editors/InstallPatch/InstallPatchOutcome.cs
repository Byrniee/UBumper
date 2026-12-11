namespace UBumper.Abstractions.Editors.InstallPatch;

/// <summary>
/// What a successful install request did.
/// </summary>
public enum InstallPatchOutcome
{
    /// <summary>
    /// The target was installed.
    /// </summary>
    Installed = 0,

    /// <summary>
    /// The target was installed already, so nothing was downloaded.
    /// </summary>
    AlreadyInstalled = 1,
}
