using System.Globalization;
using System.Text.Json;
using UBumper.Domain.Cli;
using UBumper.Domain.Results;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Cli;

/// <summary>
/// Reads the CLI's version with <c>unity --version</c>. Version 1.3 answers with a JSON envelope; plain text
/// (<c>1.2.0</c>), which older versions may print, is read as well so they can be reported as too old.
/// </summary>
internal sealed class UnityCliVersionReader : IUnityCliVersionReader
{
    private readonly ICliRunner _runner;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnityCliVersionReader"/> class.
    /// </summary>
    /// <param name="runner">Runs the CLI.</param>
    public UnityCliVersionReader(ICliRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public async Task<OperationResult<Version>> GetVersionAsync(CancellationToken cancellationToken)
    {
        OperationResult<CliProcessResult> run = await _runner.RunAsync(["--version"], CliTimeouts.Query, cancellationToken).ConfigureAwait(false);
        if (!run.IsSuccess)
        {
            return OperationResult<Version>.Failure(run.Error);
        }

        string output = run.Value.StandardOutput.Trim();
        string? text = ReadEnvelopeVersion(output) ?? output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        Version? version = ParseVersion(text);
        if (version is null)
        {
            string detail = run.Value.ExitCode != CliExitCode.Success && !string.IsNullOrWhiteSpace(run.Value.StandardError)
                ? run.Value.StandardError.Trim()
                : "its output did not contain a version";
            return OperationResult<Version>.Failure(ErrorKind.InvalidOutput, $"unity --version could not be read: {detail}.");
        }

        return OperationResult<Version>.Success(version);
    }

    /// <summary>
    /// Reads a version such as <c>1.3.0</c>, <c>v1.3</c> or <c>1.4.0-beta.2</c>; anything after the numbers is
    /// ignored.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The version, or <see langword="null"/>.</returns>
    internal static Version? ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        ReadOnlySpan<char> span = text.AsSpan().Trim().TrimStart('v');
        int end = 0;
        while (end < span.Length && (char.IsAsciiDigit(span[end]) || span[end] == '.'))
        {
            end++;
        }

        string numbers = span[..end].TrimEnd('.').ToString();
        int[] parts = numbers.Split('.', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : -1)
            .ToArray();
        if (parts.Length < 2 || parts.Length > 4 || parts.Any(part => part < 0))
        {
            return null;
        }

        return parts.Length switch
        {
            2 => new Version(parts[0], parts[1]),
            3 => new Version(parts[0], parts[1], parts[2]),
            _ => new Version(parts[0], parts[1], parts[2], parts[3]),
        };
    }

    private static string? ReadEnvelopeVersion(string output)
    {
        if (!output.StartsWith('{'))
        {
            return null;
        }

        try
        {
            CliEnvelopeDto<CliVersionDto>? envelope = JsonSerializer.Deserialize(output, UnityCliJsonContext.Default.CliEnvelopeDtoCliVersionDto);
            return envelope?.Data?.Version;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
