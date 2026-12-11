using Avalonia.Controls;
using Avalonia.Interactivity;

namespace UBumper.Desktop.Views;

/// <summary>
/// A small window with a message and an OK button.
/// </summary>
internal sealed partial class MessageWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MessageWindow"/> class.
    /// </summary>
    public MessageWindow()
    {
        InitializeComponent();
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
