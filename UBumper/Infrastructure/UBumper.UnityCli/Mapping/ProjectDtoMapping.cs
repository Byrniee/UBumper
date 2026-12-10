using UBumper.Domain.Projects;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="ProjectDto"/> to <see cref="UnityProject"/>.
/// </summary>
internal static class ProjectDtoMapping
{
    /// <summary>
    /// Maps one registered-project row.
    /// </summary>
    /// <param name="dto">The row.</param>
    /// <returns>The project, or <see langword="null"/> when it has no path or its version cannot be read.</returns>
    public static UnityProject? MapToUnityProject(this ProjectDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Path) || !EditorVersion.TryParse(dto.Version, out EditorVersion? version))
        {
            return null;
        }

        DateTimeOffset? lastModified = dto.LastModified is > 0 and long milliseconds
            ? DateTimeOffset.FromUnixTimeMilliseconds(milliseconds)
            : null;

        return new UnityProject(
            string.IsNullOrWhiteSpace(dto.Title) ? Path.GetFileName(dto.Path.TrimEnd('\\', '/')) : dto.Title,
            dto.Path,
            version,
            string.IsNullOrWhiteSpace(dto.Changeset) ? null : dto.Changeset,
            dto.Architecture ?? string.Empty,
            lastModified,
            dto.IsFavorite);
    }
}
