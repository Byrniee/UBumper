namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// A pinned project in the settings list.
/// </summary>
/// <param name="ProjectPath">The project's folder.</param>
internal sealed record PinnedProjectViewModel(string ProjectPath)
{
    /// <summary>
    /// Gets the project's folder name, shown as its name.
    /// </summary>
    public string Name => System.IO.Path.GetFileName(ProjectPath.TrimEnd('/', '\\')) is { Length: > 0 } name ? name : ProjectPath;
}
