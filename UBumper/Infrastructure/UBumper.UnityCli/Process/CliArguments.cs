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
    /// The flags a streaming command gets: one JSON object per line (progress frames, then a result frame) instead
    /// of one envelope at the end, and nothing that could wait on a person.
    /// </summary>
    public static readonly IReadOnlyList<string> StreamingFlags =
    [
        "--format",
        "ndjson",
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
        return Build(commandArguments, GlobalFlags);
    }

    /// <summary>
    /// Adds a set of global flags to a command, before a <c>--</c> separator if there is one.
    /// </summary>
    /// <param name="commandArguments">The command and its own arguments.</param>
    /// <param name="globalFlags">The flags to add: <see cref="GlobalFlags"/> or <see cref="StreamingFlags"/>.</param>
    /// <returns>The full argument list.</returns>
    public static IReadOnlyList<string> Build(IReadOnlyList<string> commandArguments, IReadOnlyList<string> globalFlags)
    {
        ArgumentNullException.ThrowIfNull(commandArguments);
        ArgumentNullException.ThrowIfNull(globalFlags);

        int separator = -1;
        for (int i = 0; i < commandArguments.Count; i++)
        {
            if (commandArguments[i] == "--")
            {
                separator = i;
                break;
            }
        }

        List<string> arguments = new(commandArguments.Count + globalFlags.Count);
        if (separator < 0)
        {
            arguments.AddRange(commandArguments);
            arguments.AddRange(globalFlags);
        }
        else
        {
            arguments.AddRange(commandArguments.Take(separator));
            arguments.AddRange(globalFlags);
            arguments.AddRange(commandArguments.Skip(separator));
        }

        return arguments;
    }
}
