using System.Text;

namespace UBumper.Platform.Startup;

/// <summary>
/// The Linux start-at-login entry: <c>$XDG_CONFIG_HOME/autostart/ubumper.desktop</c> (by default
/// <c>~/.config/autostart/ubumper.desktop</c>), which XDG-compliant desktops start at login.
/// </summary>
internal sealed class LinuxAutostartEntry : FileStartAtLoginEntry
{
    /// <summary>
    /// The autostart file's name.
    /// </summary>
    internal const string FileName = "ubumper.desktop";

    /// <summary>
    /// Initializes a new instance of the <see cref="LinuxAutostartEntry"/> class.
    /// </summary>
    /// <param name="options">The autostart folder and the executable.</param>
    public LinuxAutostartEntry(StartAtLoginOptions options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public override string FilePath => Path.Combine(Options.AutostartDirectory, FileName);

    /// <summary>
    /// Quotes a path for the <c>Exec</c> key as the Desktop Entry spec asks: in double quotes, with <c>"</c>,
    /// <c>`</c>, <c>$</c> and <c>\</c> escaped by a backslash, <c>%</c> doubled, and then every backslash doubled
    /// again because the key's value is itself an escaped string.
    /// </summary>
    /// <param name="executablePath">The executable's full path.</param>
    /// <returns>The <c>Exec</c> value.</returns>
    internal static string QuoteExec(string executablePath)
    {
        StringBuilder quoted = new("\"");
        foreach (char c in executablePath)
        {
            if (c is '"' or '`' or '$' or '\\')
            {
                quoted.Append('\\');
            }
            else if (c == '%')
            {
                quoted.Append('%');
            }

            quoted.Append(c);
        }

        quoted.Append('"');
        return quoted.ToString().Replace("\\", "\\\\", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    internal override string BuildContent(string executablePath)
    {
        return $"""
            [Desktop Entry]
            Type=Application
            Name=U-Bumper
            Comment=Tells you about new Unity patch releases
            Exec={QuoteExec(executablePath)}
            Terminal=false
            X-GNOME-Autostart-enabled=true

            """.ReplaceLineEndings("\n");
    }
}
