using UBumper.Domain.Versions;

namespace UBumper.Domain.Projects;

/// <summary>
/// A Unity project registered in Unity Hub.
/// </summary>
/// <param name="Title">The project's display name.</param>
/// <param name="Path">The full path of the project folder.</param>
/// <param name="Version">The editor version the project uses.</param>
/// <param name="Changeset">The changeset of that editor version, when known.</param>
/// <param name="Architecture">The editor CPU architecture the project uses.</param>
/// <param name="LastModified">When the project was last modified, when known.</param>
/// <param name="IsFavorite">Whether the project is pinned as a favourite in Unity Hub.</param>
public sealed record UnityProject(
    string Title,
    string Path,
    EditorVersion Version,
    string? Changeset,
    string Architecture,
    DateTimeOffset? LastModified,
    bool IsFavorite);
