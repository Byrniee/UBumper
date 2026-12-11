namespace UBumper.Domain.Preferences;

/// <summary>
/// How a project is moved onto a new patch release.
/// </summary>
public enum UpgradeMode
{
    /// <summary>
    /// Rewrite the project's <c>ProjectSettings/ProjectVersion.txt</c>; the editor finishes the upgrade the next
    /// time the project is opened.
    /// </summary>
    Quick = 0,

    /// <summary>
    /// Open the project headless in the new editor so it upgrades the project, then close it.
    /// </summary>
    Full = 1,
}
