using System.Windows.Input;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// One item of the tray menu.
/// </summary>
/// <param name="Header">The text shown.</param>
/// <param name="Command">What a click does, or <see langword="null"/> for a label.</param>
/// <param name="CommandParameter">The command's parameter.</param>
/// <param name="IsEnabled">Whether it can be clicked.</param>
/// <param name="ToolTip">The tooltip, where the platform shows one.</param>
/// <param name="IsSeparator">Whether it is a separator line rather than an item.</param>
internal sealed record MenuEntry(
    string Header,
    ICommand? Command = null,
    object? CommandParameter = null,
    bool IsEnabled = true,
    string? ToolTip = null,
    bool IsSeparator = false)
{
    /// <summary>
    /// Gets a separator line.
    /// </summary>
    public static MenuEntry Separator { get; } = new(string.Empty, IsEnabled: false, IsSeparator: true);

    /// <summary>
    /// Creates a label that cannot be clicked.
    /// </summary>
    /// <param name="header">The text shown.</param>
    /// <param name="toolTip">The tooltip.</param>
    /// <returns>The label.</returns>
    public static MenuEntry Label(string header, string? toolTip = null)
    {
        return new MenuEntry(header, IsEnabled: false, ToolTip: toolTip);
    }
}
