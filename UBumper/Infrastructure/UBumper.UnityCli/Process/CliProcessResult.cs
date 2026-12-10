namespace UBumper.UnityCli.Process;

/// <summary>
/// What a finished <c>unity</c> process produced.
/// </summary>
/// <param name="ExitCode">The process exit code.</param>
/// <param name="StandardOutput">Everything written to standard output (the JSON envelope).</param>
/// <param name="StandardError">Everything written to standard error (human diagnostics only).</param>
internal sealed record CliProcessResult(int ExitCode, string StandardOutput, string StandardError);
