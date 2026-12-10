using UBumper.Domain.Editors;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="EditorUpgradeDto"/> to <see cref="PatchUpgrade"/>.
/// </summary>
internal static class EditorUpgradeDtoMapping
{
    /// <summary>
    /// Maps one dry-run upgrade row.
    /// </summary>
    /// <param name="dto">The row.</param>
    /// <returns>The upgrade, or <see langword="null"/> when the installed version cannot be read.
    /// An unreadable target maps to no target.</returns>
    public static PatchUpgrade? MapToPatchUpgrade(this EditorUpgradeDto dto)
    {
        if (!EditorVersion.TryParse(dto.Current, out EditorVersion? current))
        {
            return null;
        }

        EditorVersion? target = dto.UpgradeAvailable && EditorVersion.TryParse(dto.Target, out EditorVersion? parsed) ? parsed : null;
        return new PatchUpgrade(current, dto.Architecture ?? string.Empty, target);
    }
}
