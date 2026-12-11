using CommunityToolkit.Mvvm.ComponentModel;
using UBumper.Abstractions.Projects.UpgradeProjects;
using UBumper.Desktop.Mapping;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// One project's line on the Upgrading page.
/// </summary>
internal sealed partial class ProjectProgressViewModel : ObservableObject
{
    private readonly EditorVersion _target;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectProgressViewModel"/> class.
    /// </summary>
    /// <param name="title">The project's name.</param>
    /// <param name="target">The version it is moved to.</param>
    public ProjectProgressViewModel(string title, EditorVersion target)
    {
        Title = title;
        _target = target;
        StatusText = "Waiting";
    }

    /// <summary>
    /// Gets the project's name.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// Gets or sets where the project is.
    /// </summary>
    [ObservableProperty]
    public partial ProjectUpgradeStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the status as text.
    /// </summary>
    [ObservableProperty]
    public partial string StatusText { get; set; }

    /// <summary>
    /// Gets or sets why it was skipped or failed.
    /// </summary>
    [ObservableProperty]
    public partial string? Reason { get; set; }

    /// <summary>
    /// Shows a new state.
    /// </summary>
    /// <param name="outcome">The project's state.</param>
    public void Apply(ProjectUpgradeOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        Status = outcome.Status;
        StatusText = outcome.MapToStatusText(_target);
        Reason = outcome.Reason;
    }
}
