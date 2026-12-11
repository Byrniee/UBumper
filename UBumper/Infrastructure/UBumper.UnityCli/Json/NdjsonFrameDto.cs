namespace UBumper.UnityCli.Json;

/// <summary>
/// One line of <c>unity ... --format ndjson</c> output: a <c>progress</c> frame while the command runs, <c>row</c>
/// frames for listings, and one <c>result</c> frame at the end that carries the same members as the JSON envelope.
/// </summary>
internal sealed class NdjsonFrameDto
{
    /// <summary>
    /// The <see cref="Type"/> of a progress frame.
    /// </summary>
    public const string ProgressType = "progress";

    /// <summary>
    /// The <see cref="Type"/> of the final frame.
    /// </summary>
    public const string ResultType = "result";

    /// <summary>
    /// Gets the frame type: <c>progress</c>, <c>row</c> or <c>result</c>.
    /// </summary>
    public string? Type { get; init; }

    /// <summary>
    /// Gets how far the whole command is, from 0 to 100 (progress frames).
    /// </summary>
    public double? Pct { get; init; }

    /// <summary>
    /// Gets what is happening now (progress frames).
    /// </summary>
    public string? Msg { get; init; }

    /// <summary>
    /// Gets the install stage, <c>download</c> or <c>install</c> (progress frames).
    /// </summary>
    public string? Phase { get; init; }

    /// <summary>
    /// Gets a value indicating whether the command succeeded (the result frame).
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the errors; the first one's code is the one to branch on (the result frame).
    /// </summary>
    public IReadOnlyList<CliErrorDto>? Errors { get; init; }
}
