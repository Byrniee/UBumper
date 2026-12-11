using UBumper.Desktop.Services;
using UBumper.Desktop.ViewModels.UpdateFlow;

namespace UBumper.Desktop.Views;

/// <summary>
/// Creates <see cref="UpdateWindow"/> instances.
/// </summary>
internal sealed class UpdateWindowFactory : IUpdateWindowFactory
{
    /// <inheritdoc />
    public IUpdateWindow Create(UpdateViewModel viewModel)
    {
        return new UpdateWindow(viewModel);
    }
}
