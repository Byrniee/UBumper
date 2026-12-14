namespace UBumper.Persistence.Json;

/// <summary>
/// How one snooze until a project is opened is stored.
/// </summary>
internal sealed class SnoozeUntilOpenedDocument
{
    /// <summary>
    /// Gets or sets the snoozed version, such as <c>6000.3.30f1</c>.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Gets or sets when the version was snoozed.
    /// </summary>
    public DateTimeOffset? SnoozedAt { get; set; }
}
