using System.Text.Json;
using System.Text.Json.Serialization;

namespace UBumper.UnityCli.Json;

/// <summary>
/// Source-generated JSON metadata for the Unity CLI envelopes.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    NumberHandling = JsonNumberHandling.AllowReadingFromString)]
[JsonSerializable(typeof(CliEnvelopeDto<JsonElement>))]
[JsonSerializable(typeof(CliEnvelopeDto<IReadOnlyList<EditorUpgradeDto>>))]
[JsonSerializable(typeof(CliEnvelopeDto<ItemListDto<InstalledEditorDto>>))]
[JsonSerializable(typeof(CliEnvelopeDto<ItemListDto<ProjectDto>>))]
[JsonSerializable(typeof(CliEnvelopeDto<ItemListDto<ReleaseSummaryDto>>))]
[JsonSerializable(typeof(CliEnvelopeDto<ItemListDto<RunningEditorDto>>))]
[JsonSerializable(typeof(CliEnvelopeDto<CliVersionDto>))]
[JsonSerializable(typeof(CliEnvelopeDto<ReleaseInfoDto>))]
[JsonSerializable(typeof(NdjsonFrameDto))]
internal sealed partial class UnityCliJsonContext : JsonSerializerContext
{
}
