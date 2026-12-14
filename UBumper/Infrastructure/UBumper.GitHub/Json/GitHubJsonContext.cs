using System.Text.Json.Serialization;

namespace UBumper.GitHub.Json;

/// <summary>
/// Source-generated JSON reading for GitHub responses.
/// </summary>
[JsonSerializable(typeof(GitHubReleaseDto))]
internal sealed partial class GitHubJsonContext : JsonSerializerContext
{
}
