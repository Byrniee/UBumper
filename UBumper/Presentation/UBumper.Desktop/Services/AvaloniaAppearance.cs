using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using UBumper.Desktop.Theming;
using UBumper.Domain.Preferences;

namespace UBumper.Desktop.Services;

/// <summary>
/// Applies the theme and accent colour through the application's resources, so open windows follow at once.
/// </summary>
internal sealed class AvaloniaAppearance : IAppearance
{
    /// <summary>
    /// The resource key of the filled accent brush.
    /// </summary>
    public const string AccentBrushKey = "UBAccentBrush";

    private Color _accent = AccentPalette.Parse(null);
    private bool _listening;

    /// <inheritdoc />
    public void Apply(AppTheme theme, string accentColour)
    {
        Avalonia.Application? app = Avalonia.Application.Current;
        if (app is null)
        {
            return;
        }

        _accent = AccentPalette.Parse(accentColour);
        app.RequestedThemeVariant = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };

        FluentTheme? fluent = app.Styles.OfType<FluentTheme>().FirstOrDefault();
        if (fluent is not null)
        {
            SetPaletteAccent(fluent, ThemeVariant.Light, _accent);
            SetPaletteAccent(fluent, ThemeVariant.Dark, _accent);
        }

        if (!_listening)
        {
            // A System theme flips when the operating system does, and the text shades depend on it.
            app.ActualThemeVariantChanged += (_, _) => ApplyShades(app);
            _listening = true;
        }

        ApplyShades(app);
    }

    private static void SetPaletteAccent(FluentTheme fluent, ThemeVariant variant, Color accent)
    {
        if (fluent.Palettes.TryGetValue(variant, out ColorPaletteResources? palette))
        {
            palette.Accent = accent;
        }
        else
        {
            fluent.Palettes[variant] = new ColorPaletteResources { Accent = accent };
        }
    }

    private void ApplyShades(Avalonia.Application app)
    {
        bool isDark = app.ActualThemeVariant == ThemeVariant.Dark;
        app.Resources[AccentBrushKey] = new SolidColorBrush(_accent);
        app.Resources["UBAccentHoverBrush"] = new SolidColorBrush(AccentPalette.Hover(_accent));
        app.Resources["UBAccentPressedBrush"] = new SolidColorBrush(AccentPalette.Pressed(_accent));
        app.Resources["UBOnAccentBrush"] = new SolidColorBrush(AccentPalette.ForegroundOn(_accent));
        app.Resources["UBAccentSoftBrush"] = new SolidColorBrush(AccentPalette.Soft(_accent, isDark));
        app.Resources["UBAccentTextBrush"] = new SolidColorBrush(AccentPalette.Text(_accent, isDark));
    }
}
