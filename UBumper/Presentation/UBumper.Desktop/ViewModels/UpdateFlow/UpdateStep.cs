namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// The page the Update window shows.
/// </summary>
internal enum UpdateStep
{
    /// <summary>
    /// Installing the new editor.
    /// </summary>
    Install = 0,

    /// <summary>
    /// Asking the user to accept module licence terms before the install can go on.
    /// </summary>
    Licence = 1,

    /// <summary>
    /// Choosing the projects to move, and how.
    /// </summary>
    Projects = 2,

    /// <summary>
    /// Moving the projects.
    /// </summary>
    Upgrading = 3,

    /// <summary>
    /// What happened.
    /// </summary>
    Summary = 4,
}
