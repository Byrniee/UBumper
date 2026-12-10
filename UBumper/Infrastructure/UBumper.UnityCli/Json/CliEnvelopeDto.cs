namespace UBumper.UnityCli.Json;

/// <summary>
/// The JSON envelope every <c>unity --json</c> command writes to standard output.
/// </summary>
/// <typeparam name="TData">The shape of <c>data</c> for the command.</typeparam>
internal sealed class CliEnvelopeDto<TData>
{
    /// <summary>
    /// Gets a value indicating whether the command succeeded.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the full command path, such as <c>editors info</c>.
    /// </summary>
    public string? Command { get; init; }

    /// <summary>
    /// Gets the command's result. Usually <see langword="null"/> on a failure.
    /// </summary>
    public TData? Data { get; init; }

    /// <summary>
    /// Gets the errors; the first one's code is the one to branch on.
    /// </summary>
    public IReadOnlyList<CliErrorDto>? Errors { get; init; }

    /// <summary>
    /// Gets the warnings.
    /// </summary>
    public IReadOnlyList<string>? Warnings { get; init; }
}
