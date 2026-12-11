namespace UBumper.Persistence.Json;

/// <summary>
/// How one snooze is stored.
/// </summary>
internal sealed class SnoozeDocument
{
    /// <summary>
    /// Gets or sets the snoozed version, such as <c>6000.3.30f1</c>.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Gets or sets when the snooze ends.
    /// </summary>
    public DateTimeOffset? Until { get; set; }
}
