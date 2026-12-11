using Avalonia.Media;
using UBumper.Domain.Preferences;

namespace UBumper.Desktop.Theming;

/// <summary>
/// The accent colours on offer, and the shades worked out from an accent for hover, selection and text.
/// </summary>
internal static class AccentPalette
{
    /// <summary>
    /// The accent colours offered in the settings. Each keeps white text on it at a contrast of 5:1 or more.
    /// </summary>
    public static readonly IReadOnlyList<AccentOption> Presets =
    [
        new("Teal", UserPreferences.DefaultAccentColour),
        new("Blue", "#2B5FD9"),
        new("Indigo", "#4F46E5"),
        new("Purple", "#8034B5"),
        new("Pink", "#B8306F"),
        new("Orange", "#B35300"),
        new("Green", "#2D7D32"),
        new("Graphite", "#4A5361"),
    ];

    private static readonly Color White = Colors.White;

    private static readonly Color Black = Colors.Black;

    /// <summary>
    /// Reads an accent colour, falling back to the default when it is not <c>#RRGGBB</c>.
    /// </summary>
    /// <param name="hex">The colour as <c>#RRGGBB</c>.</param>
    /// <returns>The colour.</returns>
    public static Color Parse(string? hex)
    {
        return UserPreferences.IsValidAccentColour(hex) ? Color.Parse(hex) : Color.Parse(UserPreferences.DefaultAccentColour);
    }

    /// <summary>
    /// Gets the shade a filled accent button takes under the pointer.
    /// </summary>
    /// <param name="accent">The accent colour.</param>
    /// <returns>The accent, a little darker.</returns>
    public static Color Hover(Color accent)
    {
        return Mix(accent, Black, 0.12);
    }

    /// <summary>
    /// Gets the shade a filled accent button takes while pressed.
    /// </summary>
    /// <param name="accent">The accent colour.</param>
    /// <returns>The accent, darker still.</returns>
    public static Color Pressed(Color accent)
    {
        return Mix(accent, Black, 0.24);
    }

    /// <summary>
    /// Gets the faint tint behind a selected item.
    /// </summary>
    /// <param name="accent">The accent colour.</param>
    /// <param name="isDark">Whether the dark theme is showing.</param>
    /// <returns>The accent at low opacity.</returns>
    public static Color Soft(Color accent, bool isDark)
    {
        return Color.FromArgb(isDark ? (byte)0x40 : (byte)0x22, accent.R, accent.G, accent.B);
    }

    /// <summary>
    /// Gets the accent for text and links on the window background: the accent itself on light, and a lighter
    /// shade on dark so it stays readable.
    /// </summary>
    /// <param name="accent">The accent colour.</param>
    /// <param name="isDark">Whether the dark theme is showing.</param>
    /// <returns>The text colour.</returns>
    public static Color Text(Color accent, bool isDark)
    {
        return isDark ? Mix(accent, White, 0.45) : accent;
    }

    /// <summary>
    /// Gets black or white, whichever reads better on a colour.
    /// </summary>
    /// <param name="background">The background colour.</param>
    /// <returns>White on dark colours, black on light ones.</returns>
    public static Color ForegroundOn(Color background)
    {
        double luminance = RelativeLuminance(background);
        double whiteContrast = 1.05 / (luminance + 0.05);
        double blackContrast = (luminance + 0.05) / 0.05;
        return whiteContrast >= blackContrast ? White : Black;
    }

    /// <summary>
    /// Mixes two colours.
    /// </summary>
    /// <param name="from">The first colour.</param>
    /// <param name="to">The second colour.</param>
    /// <param name="amount">How much of the second colour to use, from 0 to 1.</param>
    /// <returns>The mixed, opaque colour.</returns>
    public static Color Mix(Color from, Color to, double amount)
    {
        return Color.FromRgb(Blend(from.R, to.R, amount), Blend(from.G, to.G, amount), Blend(from.B, to.B, amount));
    }

    private static byte Blend(byte from, byte to, double amount)
    {
        return (byte)Math.Round(from + ((to - from) * amount));
    }

    private static double RelativeLuminance(Color colour)
    {
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    private static double Linear(byte channel)
    {
        double value = channel / 255.0;
        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
