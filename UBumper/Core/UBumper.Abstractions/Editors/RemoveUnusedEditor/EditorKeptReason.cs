namespace UBumper.Abstractions.Editors.RemoveUnusedEditor;

/// <summary>
/// Why an old editor was kept.
/// </summary>
public enum EditorKeptReason
{
    /// <summary>
    /// The "remove old editors" setting is off.
    /// </summary>
    SettingOff = 0,

    /// <summary>
    /// It is the version the projects were moved to.
    /// </summary>
    IsTarget = 1,

    /// <summary>
    /// It is not installed (any more).
    /// </summary>
    NotInstalled = 2,

    /// <summary>
    /// It is the Unity CLI's default editor.
    /// </summary>
    IsDefaultEditor = 3,

    /// <summary>
    /// A running editor uses it.
    /// </summary>
    InUseByRunningEditor = 4,

    /// <summary>
    /// A registered project still records it in <c>ProjectVersion.txt</c>.
    /// </summary>
    UsedByProjects = 5,

    /// <summary>
    /// Whether it is still needed could not be checked, so it was kept to be safe.
    /// </summary>
    CouldNotCheck = 6,

    /// <summary>
    /// The uninstall was tried and failed.
    /// </summary>
    UninstallFailed = 7,
}
