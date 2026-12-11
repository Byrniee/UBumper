using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using UBumper.UnityCli.Json;

namespace UBumper.UnityCli.Streaming;

/// <summary>
/// Reads one line of <c>--format ndjson</c> output. Lines that are not a JSON object, such as a stray human message,
/// are ignored rather than treated as a failure.
/// </summary>
internal static class NdjsonLineParser
{
    /// <summary>
    /// Tries to read a line as a frame.
    /// </summary>
    /// <param name="line">One line of standard output.</param>
    /// <param name="frame">The frame, or <see langword="null"/> when the line is not one.</param>
    /// <returns><see langword="true"/> when the line is a frame with a type.</returns>
    public static bool TryParse(string? line, [NotNullWhen(true)] out NdjsonFrameDto? frame)
    {
        frame = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        string trimmed = line.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return false;
        }

        try
        {
            frame = JsonSerializer.Deserialize(trimmed, UnityCliJsonContext.Default.NdjsonFrameDto);
        }
        catch (JsonException)
        {
            frame = null;
        }

        if (frame?.Type is null)
        {
            frame = null;
            return false;
        }

        return true;
    }
}
