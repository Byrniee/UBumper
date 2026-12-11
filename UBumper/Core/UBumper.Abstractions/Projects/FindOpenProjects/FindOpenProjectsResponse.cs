namespace UBumper.Abstractions.Projects.FindOpenProjects;

/// <summary>
/// The projects that are open in a running Unity editor.
/// </summary>
/// <param name="OpenProjectPaths">The requested paths, as given, that a running editor has open.</param>
public sealed record FindOpenProjectsResponse(IReadOnlyList<string> OpenProjectPaths);
