using UBumper.Domain.Releases;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="ReleaseSummaryDto"/> to <see cref="ReleaseSummary"/>.
/// </summary>
internal static class ReleaseSummaryDtoMapping
{
    /// <summary>
    /// Maps one release row.
    /// </summary>
    /// <param name="dto">The row.</param>
    /// <returns>The release, or <see langword="null"/> when its version cannot be read.</returns>
    public static ReleaseSummary? MapToReleaseSummary(this ReleaseSummaryDto dto)
    {
        if (!EditorVersion.TryParse(dto.Version, out EditorVersion? version))
        {
            return null;
        }

        return new ReleaseSummary(version, dto.Architecture ?? string.Empty, dto.Stream ?? string.Empty, dto.Lts, dto.Installed);
    }
}
