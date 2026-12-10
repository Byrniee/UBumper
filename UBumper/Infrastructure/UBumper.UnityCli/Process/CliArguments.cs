namespace UBumper.UnityCli.Process;

/// <summary>
/// Builds the full argument list for a <c>unity</c> command.
/// </summary>
internal static class CliArguments
{
    /// <summary>
    /// The flags every command gets: JSON output on standard output, and nothing that could wait on a person.
    /// </summary>
    public static readonly IReadOnlyList<string> GlobalFlags =
    [
        "--json",
        "--no-banner",
        "--non-interactive",
        "--no-color",
        "--no-pager",
    ];

    /// <summary>
    /// Adds the global flags to a command. They go before a <c>--</c> separator, if there is one,
    /// so they are never forwarded to the Unity editor.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <returns>The full argument list.</returns>
    public static IReadOnlyList<string> Build(IReadOnlyList<string> commandArguments)
    {
        ArgumentNullException.ThrowIfNull(commandArguments);

        int separator = -1;
        for (int i = 0; i < commandArguments.Count; i++)
        {
            if (commandArguments[i] == "--")
            {
                separator = i;
                break;
            }
        }

        List<string> arguments = new(commandArguments.Count + GlobalFlags.Count);
        if (separator < 0)
        {
            arguments.AddRange(commandArguments);
            arguments.AddRange(GlobalFlags);
        }
        else
        {
            arguments.AddRange(commandArguments.Take(separator));
            arguments.AddRange(GlobalFlags);
            arguments.AddRange(commandArguments.Skip(separator));
        }

        return arguments;
    }
}
