using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Platform;
using UBumper.Desktop.ViewModels;

namespace UBumper.Desktop.Tray;

/// <summary>
/// Shows the <see cref="TrayViewModel"/> as the tray icon (menu-bar item on macOS): swaps the icon when updates
/// are pending and rebuilds the menu whenever it changes.
/// </summary>
internal sealed class TrayIconPresenter : IDisposable
{
    private const string IdleIconUri = "avares://UBumper/Assets/tray.png";
    private const string PendingIconUri = "avares://UBumper/Assets/tray-pending.png";

    private readonly TrayViewModel _viewModel;
    private readonly NativeMenu _menu = new();
    private readonly WindowIcon _idleIcon;
    private readonly WindowIcon _pendingIcon;
    private TrayIcon? _trayIcon;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrayIconPresenter"/> class.
    /// </summary>
    /// <param name="viewModel">The tray view model.</param>
    public TrayIconPresenter(TrayViewModel viewModel)
    {
        _viewModel = viewModel;
        _idleIcon = LoadIcon(IdleIconUri);
        _pendingIcon = LoadIcon(PendingIconUri);
    }

    /// <summary>
    /// Creates the tray icon for an application.
    /// </summary>
    /// <param name="application">The application the icon belongs to.</param>
    public void Start(Avalonia.Application application)
    {
        _trayIcon = new TrayIcon { Menu = _menu, IsVisible = true, Command = _viewModel.OpenMainWindowCommand };
        TrayIcon.SetIcons(application, [_trayIcon]);
        _viewModel.PropertyChanged += OnViewModelChanged;
        UpdateIcon();
        RebuildMenu();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _viewModel.PropertyChanged -= OnViewModelChanged;
        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private static WindowIcon LoadIcon(string uri)
    {
        using Stream stream = AssetLoader.Open(new Uri(uri));
        return new WindowIcon(stream);
    }

    private static NativeMenuItemBase CreateItem(MenuEntry entry)
    {
        if (entry.IsSeparator)
        {
            return new NativeMenuItemSeparator();
        }

        return new NativeMenuItem(entry.Header)
        {
            Command = entry.Command,
            CommandParameter = entry.CommandParameter,
            IsEnabled = entry.IsEnabled,
            ToolTip = entry.ToolTip,
        };
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrayViewModel.HasPendingUpdates):
            case nameof(TrayViewModel.StatusText):
                UpdateIcon();
                break;
            case nameof(TrayViewModel.MenuEntries):
                RebuildMenu();
                break;
        }
    }

    private void UpdateIcon()
    {
        if (_trayIcon is null)
        {
            return;
        }

        _trayIcon.Icon = _viewModel.HasPendingUpdates ? _pendingIcon : _idleIcon;
        _trayIcon.ToolTipText = "U-Bumper: " + _viewModel.StatusText;
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();
        foreach (MenuEntry entry in _viewModel.MenuEntries)
        {
            _menu.Items.Add(CreateItem(entry));
        }
    }
}
