using System.Security;

namespace UBumper.Platform.Startup;

/// <summary>
/// The macOS start-at-login entry: a LaunchAgent, <c>~/Library/LaunchAgents/com.byrniee.ubumper.plist</c>, with
/// <c>RunAtLoad</c> set. launchd reads it at the next login.
/// </summary>
internal sealed class MacLaunchAgentEntry : FileStartAtLoginEntry
{
    /// <summary>
    /// The LaunchAgent's label, which is also its file name.
    /// </summary>
    internal const string Label = "com.byrniee.ubumper";

    /// <summary>
    /// Initializes a new instance of the <see cref="MacLaunchAgentEntry"/> class.
    /// </summary>
    /// <param name="options">The LaunchAgents folder and the executable.</param>
    public MacLaunchAgentEntry(StartAtLoginOptions options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public override string FilePath => Path.Combine(Options.LaunchAgentsDirectory, Label + ".plist");

    /// <inheritdoc />
    internal override string BuildContent(string executablePath)
    {
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>Label</key>
              <string>{Label}</string>
              <key>ProgramArguments</key>
              <array>
                <string>{SecurityElement.Escape(executablePath)}</string>
              </array>
              <key>RunAtLoad</key>
              <true/>
              <key>LimitLoadToSessionType</key>
              <string>Aqua</string>
              <key>ProcessType</key>
              <string>Interactive</string>
            </dict>
            </plist>

            """.ReplaceLineEndings("\n");
    }
}
