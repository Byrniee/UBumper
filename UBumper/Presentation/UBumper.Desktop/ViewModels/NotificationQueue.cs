using CommunityToolkit.Mvvm.ComponentModel;

namespace UBumper.Desktop.ViewModels;

/// <summary>
/// Shows one popup at a time; the others wait their turn. Popups are told apart by
/// <see cref="NotificationViewModel.Key"/>.
/// </summary>
internal sealed partial class NotificationQueue : ObservableObject
{
    private readonly List<NotificationViewModel> _waiting = [];

    /// <summary>
    /// Raised when the current popup closes, with how it closed.
    /// </summary>
    public event EventHandler<NotificationClosedEventArgs>? NotificationClosed;

    /// <summary>
    /// Gets the popup on screen, or <see langword="null"/> when none is.
    /// </summary>
    [ObservableProperty]
    public partial NotificationViewModel? Current { get; private set; }

    /// <summary>
    /// Gets the popups waiting their turn, next first.
    /// </summary>
    public IReadOnlyList<NotificationViewModel> Waiting => _waiting;

    /// <summary>
    /// Adds a popup to the end of the queue, or shows it at once when nothing is on screen. One with the same key
    /// as the popup on screen is ignored; one with the same key as a waiting popup replaces it in place.
    /// </summary>
    /// <param name="notification">The popup.</param>
    public void Enqueue(NotificationViewModel notification)
    {
        if (Current?.Key == notification.Key)
        {
            return;
        }

        int index = _waiting.FindIndex(waiting => waiting.Key == notification.Key);
        if (index >= 0)
        {
            _waiting[index] = notification;
        }
        else
        {
            _waiting.Add(notification);
        }

        if (Current is null)
        {
            ShowNext();
        }
    }

    /// <summary>
    /// Shows a popup now (from the tray menu). The popup on screen, if any, goes back to the front of the queue.
    /// </summary>
    /// <param name="notification">The popup.</param>
    public void ShowNow(NotificationViewModel notification)
    {
        if (Current?.Key == notification.Key)
        {
            return;
        }

        _waiting.RemoveAll(waiting => waiting.Key == notification.Key);
        if (Current is not null)
        {
            NotificationViewModel previous = Current;
            Detach(previous);
            _waiting.Insert(0, previous);
        }

        Show(notification);
    }

    /// <summary>
    /// Removes the popups that match, including the one on screen, without raising
    /// <see cref="NotificationClosed"/>.
    /// </summary>
    /// <param name="match">Which popups to remove.</param>
    public void RemoveWhere(Func<NotificationViewModel, bool> match)
    {
        _waiting.RemoveAll(waiting => match(waiting));
        if (Current is not null && match(Current))
        {
            Detach(Current);
            Current = null;
            ShowNext();
        }
    }

    private void ShowNext()
    {
        if (_waiting.Count == 0)
        {
            Current = null;
            return;
        }

        NotificationViewModel next = _waiting[0];
        _waiting.RemoveAt(0);
        Show(next);
    }

    private void Show(NotificationViewModel notification)
    {
        notification.Closed += OnCurrentClosed;
        Current = notification;
    }

    private void Detach(NotificationViewModel notification)
    {
        notification.Closed -= OnCurrentClosed;
    }

    private void OnCurrentClosed(object? sender, NotificationClosedEventArgs e)
    {
        if (sender is not NotificationViewModel closed || !ReferenceEquals(closed, Current))
        {
            return;
        }

        Detach(closed);
        Current = null;
        NotificationClosed?.Invoke(closed, e);
        ShowNext();
    }
}
