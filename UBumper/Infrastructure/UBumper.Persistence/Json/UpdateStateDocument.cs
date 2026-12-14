namespace UBumper.Persistence.Json;

/// <summary>
/// How <see cref="Domain.Updates.UpdateState"/> is stored. Entries that cannot be parsed are dropped on load.
/// </summary>
internal sealed class UpdateStateDocument
{
    /// <summary>
    /// Gets or sets the skipped versions, such as <c>6000.3.30f1</c>.
    /// </summary>
    public List<string>? SkippedVersions { get; set; }

    /// <summary>
    /// Gets or sets the snoozes.
    /// </summary>
    public List<SnoozeDocument>? Snoozes { get; set; }

    /// <summary>
    /// Gets or sets the snoozes that last until a project on the version's release line is opened.
    /// </summary>
    public List<SnoozeUntilOpenedDocument>? SnoozesUntilOpened { get; set; }

    /// <summary>
    /// Gets or sets the minor release lines already announced, such as <c>6000.8</c>.
    /// </summary>
    public List<string>? NotifiedMinorReleases { get; set; }

    /// <summary>
    /// Gets or sets the U-Bumper release already announced.
    /// </summary>
    public string? NotifiedAppRelease { get; set; }

    /// <summary>
    /// Gets or sets the folders of the projects pinned to their editor.
    /// </summary>
    public List<string>? PinnedProjects { get; set; }
}
