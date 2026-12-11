using Avalonia.Media;
using UBumper.Desktop.Theming;

namespace UBumper.Desktop.Tests.Theming;

public sealed class AccentPaletteTests
{
    public static TheoryData<string> PresetColours => new(AccentPalette.Presets.Select(preset => preset.Hex));

    [Theory]
    [MemberData(nameof(PresetColours))]
    public void ForegroundOn_GivesWhiteTextWithAtLeastFourAndAHalfToOneContrast_WhenTheBackgroundIsAPreset(string hex)
    {
        // Arrange
        Color accent = Color.Parse(hex);

        // Act
        Color foreground = AccentPalette.ForegroundOn(accent);

        // Assert
        Assert.Equal(Colors.White, foreground);
        Assert.True(Contrast(accent, Colors.White) >= 4.5, $"{hex} has {Contrast(accent, Colors.White):F2}:1 against white.");
    }

    [Theory]
    [MemberData(nameof(PresetColours))]
    public void Text_IsReadableOnTheDarkWindow_WhenThemeIsDark(string hex)
    {
        // Arrange
        Color window = Color.Parse("#1C1D21");

        // Act
        Color text = AccentPalette.Text(Color.Parse(hex), isDark: true);

        // Assert
        Assert.True(Contrast(text, window) >= 4.5, $"{hex} text has {Contrast(text, window):F2}:1 on the dark window.");
    }

    [Fact]
    public void ForegroundOn_GivesDarkText_WhenTheBackgroundIsLight()
    {
        // Act
        Color foreground = AccentPalette.ForegroundOn(Color.Parse("#F5D76E"));

        // Assert
        Assert.NotEqual(Colors.White, foreground);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData(null)]
    public void Parse_FallsBackToTheDefaultAccent_WhenTheColourIsInvalid(string? hex)
    {
        // Act
        Color colour = AccentPalette.Parse(hex);

        // Assert
        Assert.Equal(Color.Parse("#1F7A69"), colour);
    }

    [Fact]
    public void HoverAndPressed_AreDarkerThanTheAccent_WhenComputed()
    {
        // Arrange
        Color accent = Color.Parse("#2B5FD9");

        // Act
        Color hover = AccentPalette.Hover(accent);
        Color pressed = AccentPalette.Pressed(accent);

        // Assert
        Assert.True(Luminance(hover) < Luminance(accent));
        Assert.True(Luminance(pressed) < Luminance(hover));
    }

    private static double Contrast(Color first, Color second)
    {
        double lighter = Math.Max(Luminance(first), Luminance(second));
        double darker = Math.Min(Luminance(first), Luminance(second));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color colour)
    {
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    private static double Linear(byte channel)
    {
        double value = channel / 255d;
        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
