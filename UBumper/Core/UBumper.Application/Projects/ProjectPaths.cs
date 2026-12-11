namespace UBumper.Application.Projects;

/// <summary>
/// Compares project folder paths that may differ in separators, a trailing separator or (on Windows and macOS) case,
/// as the Hub registry and the running-editor list write them differently.
/// </summary>
internal static class ProjectPaths
{
    /// <summary>
    /// Gets the comparer for normalised paths: case-insensitive on Windows and macOS, case-sensitive elsewhere.
    /// </summary>
    public static StringComparer Comparer { get; } = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;

    /// <summary>
    /// Normalises a path for comparison: full path, platform separators, no trailing separator.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The normalised path, or the trimmed input when it is not a valid path.</returns>
    public static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        string normalized = path.Trim();
        try
        {
            normalized = Path.GetFullPath(normalized.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // Compare the text as given.
        }

        string root = Path.GetPathRoot(normalized) ?? string.Empty;
        return normalized.Length > root.Length
            ? normalized.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            : normalized;
    }

    /// <summary>
    /// Builds a set of normalised paths.
    /// </summary>
    /// <param name="paths">The paths; <see langword="null"/> entries are left out.</param>
    /// <returns>The set.</returns>
    public static HashSet<string> ToSet(IEnumerable<string?> paths)
    {
        return paths.OfType<string>().Select(Normalize).ToHashSet(Comparer);
    }
}
