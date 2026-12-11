using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Domain.Preferences;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps <see cref="ProjectUpgradeOutcome"/> to what the Upgrading and Summary pages show.
/// </summary>
internal static class ProjectUpgradeOutcomeMapping
{
    /// <summary>
    /// Maps a project's state to its status text.
    /// </summary>
    /// <param name="outcome">The project's state.</param>
    /// <param name="target">The version it is moved to.</param>
    /// <returns>The status text.</returns>
    public static string MapToStatusText(this ProjectUpgradeOutcome outcome, EditorVersion target)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        return outcome.Status switch
        {
            ProjectUpgradeStatus.Waiting => "Waiting",
            ProjectUpgradeStatus.Upgrading when outcome.Mode == UpgradeMode.Full => $"Opening in Unity {target} to upgrade it (this can take several minutes)…",
            ProjectUpgradeStatus.Upgrading => "Updating ProjectVersion.txt…",
            ProjectUpgradeStatus.Upgraded => outcome.Mode == UpgradeMode.Full ? "Upgraded (Full)" : "Moved (Quick)",
            ProjectUpgradeStatus.Skipped => "Skipped",
            ProjectUpgradeStatus.Failed => "Failed",
            ProjectUpgradeStatus.NotStarted => "Not started",
            _ => outcome.Status.ToString(),
        };
    }

    /// <summary>
    /// Maps a project's final state to its line in the summary: the name, then the reason when there is one.
    /// </summary>
    /// <param name="outcome">The project's final state.</param>
    /// <returns>The summary line.</returns>
    public static string MapToSummaryLine(this ProjectUpgradeOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        if (outcome.Status == ProjectUpgradeStatus.Upgraded)
        {
            string mode = outcome.Mode == UpgradeMode.Full ? "Full" : "Quick";
            return outcome.PreviousVersion is null ? $"{outcome.Title} ({mode})" : $"{outcome.Title}: from {outcome.PreviousVersion} ({mode})";
        }

        return string.IsNullOrWhiteSpace(outcome.Reason) ? outcome.Title : $"{outcome.Title}: {outcome.Reason}";
    }
}
