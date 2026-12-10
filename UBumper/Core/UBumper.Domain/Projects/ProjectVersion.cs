using UBumper.Domain.Versions;

namespace UBumper.Domain.Projects;

/// <summary>
/// The editor version recorded in a project's <c>ProjectSettings/ProjectVersion.txt</c>.
/// </summary>
/// <param name="Version">The editor version (<c>m_EditorVersion</c>).</param>
/// <param name="Changeset">The changeset from <c>m_EditorVersionWithRevision</c>, when the file has one.</param>
public sealed record ProjectVersion(EditorVersion Version, string? Changeset);
