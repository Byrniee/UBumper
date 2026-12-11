using Avalonia;

namespace UBumper.Desktop.Views;

/// <summary>
/// Works out where the popup goes: in the corner of the screen's working area nearest the tray. That is the
/// top-right on macOS (the menu bar), and on Windows and Linux the corner on the side where the task bar or
/// panel takes space from the screen, which is the bottom-right by default.
/// </summary>
internal static class PopupPlacement
{
    /// <summary>
    /// The gap between the popup and the edges of the working area, in device-independent pixels.
    /// </summary>
    internal const double Margin = 12;

    /// <summary>
    /// Works out the popup's top-left corner.
    /// </summary>
    /// <param name="bounds">The whole screen, in physical pixels.</param>
    /// <param name="workingArea">The screen without the task bar, panel or menu bar, in physical pixels.</param>
    /// <param name="popupSize">The popup's size, in physical pixels.</param>
    /// <param name="scaling">The screen's scale factor.</param>
    /// <param name="isMacOS">Whether this is macOS, where the tray is always top-right.</param>
    /// <returns>The top-left corner, in physical pixels.</returns>
    public static PixelPoint Calculate(PixelRect bounds, PixelRect workingArea, PixelSize popupSize, double scaling, bool isMacOS)
    {
        int margin = (int)Math.Round(Margin * scaling);
        int topInset = workingArea.Y - bounds.Y;
        int bottomInset = bounds.Bottom - workingArea.Bottom;
        int leftInset = workingArea.X - bounds.X;
        int rightInset = bounds.Right - workingArea.Right;

        bool atTop = isMacOS || topInset > bottomInset;
        bool atLeft = !isMacOS && leftInset > rightInset;

        int x = atLeft ? workingArea.X + margin : workingArea.Right - popupSize.Width - margin;
        int y = atTop ? workingArea.Y + margin : workingArea.Bottom - popupSize.Height - margin;

        // Never off the working area, even when the popup is larger than it.
        x = Math.Max(workingArea.X, Math.Min(x, workingArea.Right - popupSize.Width));
        y = Math.Max(workingArea.Y, Math.Min(y, workingArea.Bottom - popupSize.Height));
        return new PixelPoint(x, y);
    }
}
