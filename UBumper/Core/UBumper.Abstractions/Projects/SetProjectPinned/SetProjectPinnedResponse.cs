namespace UBumper.Abstractions.Projects.SetProjectPinned;

/// <summary>
/// The result of pinning or unpinning a project.
/// </summary>
/// <param name="ProjectPath">The project's folder.</param>
/// <param name="IsPinned">Whether the project is now pinned.</param>
public sealed record SetProjectPinnedResponse(string ProjectPath, bool IsPinned);
