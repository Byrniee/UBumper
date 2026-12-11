namespace UBumper.Abstractions.Projects.FindOpenProjects;

/// <summary>
/// Asks which of some projects are open in a running Unity editor.
/// </summary>
/// <param name="ProjectPaths">The full paths of the project folders.</param>
public sealed record FindOpenProjectsRequest(IReadOnlyList<string> ProjectPaths);
