using Avalonia.Media;

namespace UBumper.Desktop.Theming;

/// <summary>
/// An accent colour offered in the settings.
/// </summary>
/// <param name="Name">The colour's name, read out by screen readers.</param>
/// <param name="Hex">The colour as <c>#RRGGBB</c>.</param>
internal sealed record AccentOption(string Name, string Hex)
{
    /// <summary>
    /// Gets a brush of the colour, for the swatch.
    /// </summary>
    public IBrush Brush { get; } = new SolidColorBrush(Color.Parse(Hex));
}
