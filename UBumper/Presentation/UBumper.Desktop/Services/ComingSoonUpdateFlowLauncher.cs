using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Desktop.ViewModels;
using UBumper.Desktop.Views;

namespace UBumper.Desktop.Services;

/// <summary>
/// Stands in for the install flow until it is built: says it is coming and installs nothing.
/// </summary>
internal sealed class ComingSoonUpdateFlowLauncher : IUpdateFlowLauncher
{
    /// <inheritdoc />
    public Task LaunchAsync(PatchUpdate update, CancellationToken cancellationToken)
    {
        string text = $"U-Bumper cannot install Unity {update.Target} yet; that arrives in a later version. "
            + "For now, install it from Unity Hub.";
        MessageWindow window = new()
        {
            DataContext = new MessageViewModel("Installing is coming soon", text),
        };
        window.Show();
        return Task.CompletedTask;
    }
}
