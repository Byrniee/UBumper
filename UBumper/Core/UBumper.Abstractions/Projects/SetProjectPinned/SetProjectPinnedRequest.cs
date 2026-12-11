namespace UBumper.Abstractions.Projects.SetProjectPinned;

/// <summary>
/// Pins a project to its editor, so U-Bumper never offers it a patch, or unpins it.
/// </summary>
/// <param name="ProjectPath">The project's folder, as the Unity Hub lists it.</param>
/// <param name="IsPinned">Whether the project is pinned.</param>
public sealed record SetProjectPinnedRequest(string ProjectPath, bool IsPinned);
