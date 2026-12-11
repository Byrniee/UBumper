using UBumper.Abstractions.Projects.UpgradeProjects;

namespace UBumper.Application.Mapping;

/// <summary>
/// Maps <see cref="ProjectUpgradeItem"/> to <see cref="ProjectUpgradeOutcome"/>.
/// </summary>
internal static class ProjectUpgradeItemMapping
{
    /// <summary>
    /// Maps a requested project to its state before the run starts: waiting.
    /// </summary>
    /// <param name="item">The requested project.</param>
    /// <param name="index">Its position in the request.</param>
    /// <returns>The waiting state.</returns>
    public static ProjectUpgradeOutcome MapToProjectUpgradeOutcome(this ProjectUpgradeItem item, int index)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new ProjectUpgradeOutcome(index, item.Path, item.Title, item.Mode, ProjectUpgradeStatus.Waiting, null, null);
    }
}
