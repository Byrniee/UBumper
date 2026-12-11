using UBumper.Domain.Preferences;

namespace UBumper.Desktop.Services;

/// <summary>
/// Applies the theme and accent colour to every window.
/// </summary>
internal interface IAppearance
{
    /// <summary>
    /// Applies a theme and accent colour. Open windows change at once.
    /// </summary>
    /// <param name="theme">The colour scheme.</param>
    /// <param name="accentColour">The accent colour, as <c>#RRGGBB</c>.</param>
    void Apply(AppTheme theme, string accentColour);
}
