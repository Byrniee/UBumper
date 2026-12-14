using System.Text.Json.Serialization;

namespace UBumper.GitHub.Json;

/// <summary>
/// The parts of GitHub's release response U-Bumper reads.
/// </summary>
internal sealed class GitHubReleaseDto
{
    /// <summary>
    /// Gets or sets the release's tag, such as <c>v1.1.0</c>.
    /// </summary>
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }

    /// <summary>
    /// Gets or sets the release notes.
    /// </summary>
    [JsonPropertyName("body")]
    public string? Body { get; set; }

    /// <summary>
    /// Gets or sets the address of the release's web page.
    /// </summary>
    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    /// <summary>
    /// Gets or sets when the release was published.
    /// </summary>
    [JsonPropertyName("published_at")]
    public DateTimeOffset? PublishedAt { get; set; }
}
