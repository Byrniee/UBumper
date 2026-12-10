using UBumper.Domain.Editors;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="InstalledEditorDto"/> to <see cref="InstalledEditor"/>.
/// </summary>
internal static class InstalledEditorDtoMapping
{
    /// <summary>
    /// Maps one installed-editor row.
    /// </summary>
    /// <param name="dto">The row.</param>
    /// <returns>The editor, or <see langword="null"/> when its version cannot be read.</returns>
    public static InstalledEditor? MapToInstalledEditor(this InstalledEditorDto dto)
    {
        if (!EditorVersion.TryParse(dto.Version, out EditorVersion? version))
        {
            return null;
        }

        return new InstalledEditor(
            version,
            dto.Architecture ?? string.Empty,
            dto.Location ?? string.Empty,
            dto.ModuleNames ?? [],
            dto.Default);
    }
}
