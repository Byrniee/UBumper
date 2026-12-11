using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps a ticked <see cref="ProjectChoiceViewModel"/> to the project to move.
/// </summary>
internal static class ProjectChoiceViewModelMapping
{
    /// <summary>
    /// Maps a checklist entry to an upgrade request entry.
    /// </summary>
    /// <param name="choice">The checklist entry.</param>
    /// <returns>The request entry.</returns>
    public static ProjectUpgradeItem MapToProjectUpgradeItem(this ProjectChoiceViewModel choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return new ProjectUpgradeItem(choice.Path, choice.Title, choice.Mode);
    }
}
