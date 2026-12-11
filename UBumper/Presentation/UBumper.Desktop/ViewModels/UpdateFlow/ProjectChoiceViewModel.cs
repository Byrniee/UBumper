using CommunityToolkit.Mvvm.ComponentModel;
using UBumper.Domain.Preferences;
using UBumper.Domain.Projects;

namespace UBumper.Desktop.ViewModels.UpdateFlow;

/// <summary>
/// One project in the Projects checklist: whether to move it, and Quick or Full.
/// </summary>
internal sealed partial class ProjectChoiceViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectChoiceViewModel"/> class.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <param name="defaultMode">The mode chosen at first.</param>
    /// <param name="isOpen">Whether a running editor has it open; an open project cannot be chosen.</param>
    public ProjectChoiceViewModel(UnityProject project, UpgradeMode defaultMode, bool isOpen)
    {
        ArgumentNullException.ThrowIfNull(project);

        Project = project;
        IsOpen = isOpen;
        IsSelected = !isOpen;
        Mode = defaultMode;
    }

    /// <summary>
    /// Gets the project.
    /// </summary>
    public UnityProject Project { get; }

    /// <summary>
    /// Gets the project's name.
    /// </summary>
    public string Title => Project.Title;

    /// <summary>
    /// Gets the project's folder.
    /// </summary>
    public string Path => Project.Path;

    /// <summary>
    /// Gets the version the project uses now.
    /// </summary>
    public string VersionText => Project.Version.ToString();

    /// <summary>
    /// Gets a value indicating whether a running editor has the project open.
    /// </summary>
    public bool IsOpen { get; }

    /// <summary>
    /// Gets a value indicating whether the project can be chosen: it is not open in an editor.
    /// </summary>
    public bool CanSelect => !IsOpen;

    /// <summary>
    /// Gets or sets a value indicating whether the project is ticked.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChosen))]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets how the project is moved.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModeIndex), nameof(IsQuick), nameof(IsFull))]
    public partial UpgradeMode Mode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the project moves the Quick way. Bound to the Quick segment.
    /// </summary>
    public bool IsQuick
    {
        get
        {
            return Mode == UpgradeMode.Quick;
        }

        set
        {
            if (value)
            {
                Mode = UpgradeMode.Quick;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the project moves the Full way. Bound to the Full segment.
    /// </summary>
    public bool IsFull
    {
        get
        {
            return Mode == UpgradeMode.Full;
        }

        set
        {
            if (value)
            {
                Mode = UpgradeMode.Full;
            }
        }
    }

    /// <summary>
    /// Gets or sets the mode as the drop-down's index: 0 for Quick, 1 for Full.
    /// </summary>
    public int ModeIndex
    {
        get => Mode == UpgradeMode.Full ? 1 : 0;
        set => Mode = value == 1 ? UpgradeMode.Full : UpgradeMode.Quick;
    }

    /// <summary>
    /// Gets a value indicating whether the project will be moved: ticked and not open.
    /// </summary>
    public bool IsChosen => IsSelected && CanSelect;

    /// <summary>
    /// Keeps an open project unticked.
    /// </summary>
    /// <param name="value">The new value.</param>
    partial void OnIsSelectedChanged(bool value)
    {
        if (value && IsOpen)
        {
            IsSelected = false;
        }
    }
}
