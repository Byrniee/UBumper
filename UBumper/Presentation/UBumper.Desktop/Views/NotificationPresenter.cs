using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Microsoft.Extensions.Logging;
using UBumper.Desktop.ViewModels;

namespace UBumper.Desktop.Views;

/// <summary>
/// Shows the queue's current popup in a <see cref="NotificationWindow"/> next to the tray, and hides it when
/// there is none.
/// </summary>
internal sealed class NotificationPresenter : IDisposable
{
    private readonly NotificationQueue _queue;
    private readonly ILogger<NotificationPresenter> _logger;
    private NotificationWindow? _window;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationPresenter"/> class.
    /// </summary>
    /// <param name="queue">The popup queue.</param>
    /// <param name="logger">The logger.</param>
    public NotificationPresenter(NotificationQueue queue, ILogger<NotificationPresenter> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    /// <summary>
    /// Starts following the queue, showing a popup at once if one is waiting.
    /// </summary>
    public void Start()
    {
        _queue.PropertyChanged += OnQueueChanged;
        Present(_queue.Current);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _queue.PropertyChanged -= OnQueueChanged;
        _window?.Close();
        _window = null;
    }

    private void OnQueueChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NotificationQueue.Current))
        {
            Present(_queue.Current);
        }
    }

    private void Present(NotificationViewModel? notification)
    {
        if (notification is null)
        {
            _window?.Hide();
            return;
        }

        NotificationWindow window = EnsureWindow();
        window.DataContext = notification;
        if (!window.IsVisible)
        {
            // Placed once laid out (see OnSizeChanged); hidden until then so it never flashes elsewhere.
            window.Opacity = 0;
            window.Show();
        }

        Place(window);
        _ = MarkShownAsync(notification);
    }

    private NotificationWindow EnsureWindow()
    {
        if (_window is not null)
        {
            return _window;
        }

        _window = new NotificationWindow();
        _window.SizeChanged += (_, _) => Place(_window);
        _window.Closing += (_, e) =>
        {
            // Alt+F4 and the like hide the popup until the next check, as the ✕ button does.
            if (_window.DataContext is NotificationViewModel current && !e.IsProgrammatic)
            {
                e.Cancel = true;
                current.DismissCommand.Execute(null);
            }
        };
        return _window;
    }

    private void Place(NotificationWindow window)
    {
        Screen? screen = window.Screens.Primary ?? window.Screens.ScreenFromWindow(window);
        if (screen is null || window.Bounds.Width <= 0 || window.Bounds.Height <= 0)
        {
            return;
        }

        double scaling = screen.Scaling;
        PixelSize size = new((int)Math.Ceiling(window.Bounds.Width * scaling), (int)Math.Ceiling(window.Bounds.Height * scaling));
        window.Position = PopupPlacement.Calculate(screen.Bounds, screen.WorkingArea, size, scaling, OperatingSystem.IsMacOS());
        window.Opacity = 1;
    }

    private async Task MarkShownAsync(NotificationViewModel notification)
    {
        try
        {
            await notification.OnShownAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not finish showing {Notification}", notification.Key);
        }
    }
}
