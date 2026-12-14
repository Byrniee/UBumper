namespace UBumper.Persistence.Json;

/// <summary>
/// How <see cref="Domain.Preferences.UserPreferences"/> is stored. Every field is optional: a missing or invalid
/// field falls back to its default, so files written by older or newer versions still load.
/// </summary>
internal sealed class UserPreferencesDocument
{
    /// <summary>
    /// Gets or sets the poll interval.
    /// </summary>
    public TimeSpan? PollInterval { get; set; }

    /// <summary>
    /// Gets or sets whether old editors are removed.
    /// </summary>
    public bool? RemoveOldEditors { get; set; }

    /// <summary>
    /// Gets or sets the default upgrade mode by name, such as <c>Quick</c>.
    /// </summary>
    public string? DefaultUpgradeMode { get; set; }

    /// <summary>
    /// Gets or sets whether U-Bumper starts at login.
    /// </summary>
    public bool? StartAtLogin { get; set; }

    /// <summary>
    /// Gets or sets whether minor releases are announced.
    /// </summary>
    public bool? NotifyAboutMinorReleases { get; set; }

    /// <summary>
    /// Gets or sets whether to tell the user about new releases of U-Bumper.
    /// </summary>
    public bool? NotifyAboutAppReleases { get; set; }

    /// <summary>
    /// Gets or sets the colour scheme: System, Light or Dark.
    /// </summary>
    public string? Theme { get; set; }

    /// <summary>
    /// Gets or sets the accent colour, as <c>#RRGGBB</c>.
    /// </summary>
    public string? AccentColour { get; set; }
}
