using System.Text.Json.Serialization;

namespace UBumper.Persistence.Json;

/// <summary>
/// Source-generated JSON metadata for the stored files.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(UserPreferencesDocument))]
[JsonSerializable(typeof(UpdateStateDocument))]
internal sealed partial class PersistenceJsonContext : JsonSerializerContext
{
}
