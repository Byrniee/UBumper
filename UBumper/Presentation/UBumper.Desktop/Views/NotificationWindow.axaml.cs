using Avalonia.Controls;

namespace UBumper.Desktop.Views;

/// <summary>
/// The borderless, always-on-top popup that shows one notification.
/// </summary>
internal sealed partial class NotificationWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationWindow"/> class.
    /// </summary>
    public NotificationWindow()
    {
        InitializeComponent();
    }
}
