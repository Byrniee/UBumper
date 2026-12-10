using UBumper.Domain.Editors;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Mapping;

/// <summary>
/// Maps <see cref="RunningEditorDto"/> to <see cref="RunningEditor"/>.
/// </summary>
internal static class RunningEditorDtoMapping
{
    /// <summary>
    /// Maps one running-editor row. An unreadable version maps to an unknown version.
    /// </summary>
    /// <param name="dto">The row.</param>
    /// <returns>The running editor.</returns>
    public static RunningEditor MapToRunningEditor(this RunningEditorDto dto)
    {
        EditorVersion? version = EditorVersion.TryParse(dto.EditorVersion, out EditorVersion? parsed) ? parsed : null;
        return new RunningEditor(dto.Pid, string.IsNullOrWhiteSpace(dto.ProjectPath) ? null : dto.ProjectPath, version);
    }
}
