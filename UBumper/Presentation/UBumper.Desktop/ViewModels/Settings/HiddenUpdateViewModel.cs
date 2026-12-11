using UBumper.Domain.Versions;

namespace UBumper.Desktop.ViewModels.Settings;

/// <summary>
/// A skipped or snoozed patch release in the Settings window.
/// </summary>
/// <param name="Version">The version.</param>
/// <param name="IsSnoozed">Whether it is snoozed; otherwise it is skipped.</param>
/// <param name="Description">What is shown, such as <c>Skipped</c> or <c>Snoozed until Fri 12 Dec 09:00</c>.</param>
internal sealed record HiddenUpdateViewModel(EditorVersion Version, bool IsSnoozed, string Description)
{
    /// <summary>
    /// Gets the version text, such as <c>6000.3.30f1</c>.
    /// </summary>
    public string VersionText => Version.ToString();
}
