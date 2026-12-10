using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace UBumper.Domain.Versions;

/// <summary>
/// A Unity editor version such as <c>6000.3.27f2</c>, <c>2022.3.62f3</c> or <c>6000.4.0b5</c>:
/// <c>Major.Minor.Patch</c>, then a stream letter and a revision number.
/// </summary>
public sealed record EditorVersion : IComparable<EditorVersion>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EditorVersion"/> class.
    /// </summary>
    /// <param name="major">The major version, such as <c>6000</c> or <c>2022</c>.</param>
    /// <param name="minor">The minor version.</param>
    /// <param name="patch">The patch version.</param>
    /// <param name="stream">The release stream.</param>
    /// <param name="revision">The revision within the stream, such as the <c>2</c> in <c>27f2</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A number is negative.</exception>
    public EditorVersion(int major, int minor, int patch, ReleaseStream stream, int revision)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(major);
        ArgumentOutOfRangeException.ThrowIfNegative(minor);
        ArgumentOutOfRangeException.ThrowIfNegative(patch);
        ArgumentOutOfRangeException.ThrowIfNegative(revision);
        if (!Enum.IsDefined(stream))
        {
            throw new ArgumentOutOfRangeException(nameof(stream));
        }

        Major = major;
        Minor = minor;
        Patch = patch;
        Stream = stream;
        Revision = revision;
    }

    /// <summary>
    /// Gets the major version, such as <c>6000</c> or <c>2022</c>.
    /// </summary>
    public int Major { get; }

    /// <summary>
    /// Gets the minor version.
    /// </summary>
    public int Minor { get; }

    /// <summary>
    /// Gets the patch version.
    /// </summary>
    public int Patch { get; }

    /// <summary>
    /// Gets the release stream.
    /// </summary>
    public ReleaseStream Stream { get; }

    /// <summary>
    /// Gets the revision within the stream, such as the <c>2</c> in <c>27f2</c>.
    /// </summary>
    public int Revision { get; }

    /// <summary>
    /// Gets the release line (Major.Minor) this version belongs to.
    /// </summary>
    public ReleaseLine ReleaseLine => new(Major, Minor);

    /// <summary>
    /// Compares two versions.
    /// </summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is older than <paramref name="right"/>.</returns>
    public static bool operator <(EditorVersion? left, EditorVersion? right)
    {
        return Compare(left, right) < 0;
    }

    /// <summary>
    /// Compares two versions.
    /// </summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is newer than <paramref name="right"/>.</returns>
    public static bool operator >(EditorVersion? left, EditorVersion? right)
    {
        return Compare(left, right) > 0;
    }

    /// <summary>
    /// Compares two versions.
    /// </summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is older than or equal to <paramref name="right"/>.</returns>
    public static bool operator <=(EditorVersion? left, EditorVersion? right)
    {
        return Compare(left, right) <= 0;
    }

    /// <summary>
    /// Compares two versions.
    /// </summary>
    /// <param name="left">The left version.</param>
    /// <param name="right">The right version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is newer than or equal to <paramref name="right"/>.</returns>
    public static bool operator >=(EditorVersion? left, EditorVersion? right)
    {
        return Compare(left, right) >= 0;
    }

    /// <summary>
    /// Parses a Unity editor version.
    /// </summary>
    /// <param name="text">The version text, such as <c>6000.3.27f2</c>.</param>
    /// <returns>The parsed version.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a Unity editor version.</exception>
    public static EditorVersion Parse(string text)
    {
        if (!TryParse(text, out EditorVersion? version))
        {
            throw new FormatException($"'{text}' is not a Unity editor version.");
        }

        return version;
    }

    /// <summary>
    /// Tries to parse a Unity editor version. Surrounding white space is ignored; anything else that does not
    /// match <c>Major.Minor.Patch</c> followed by a stream letter (<c>a</c>, <c>b</c>, <c>f</c>, <c>p</c> or
    /// <c>x</c>) and a revision fails, including China-specific suffixes such as <c>f1c1</c>.
    /// </summary>
    /// <param name="text">The version text, such as <c>6000.3.27f2</c>.</param>
    /// <param name="version">The parsed version, or <see langword="null"/> when parsing fails.</param>
    /// <returns><see langword="true"/> when <paramref name="text"/> was parsed.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, [NotNullWhen(true)] out EditorVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        ReadOnlySpan<char> span = text.AsSpan().Trim();
        int firstDot = span.IndexOf('.');
        if (firstDot <= 0)
        {
            return false;
        }

        ReadOnlySpan<char> rest = span[(firstDot + 1)..];
        int secondDot = rest.IndexOf('.');
        if (secondDot <= 0)
        {
            return false;
        }

        ReadOnlySpan<char> tail = rest[(secondDot + 1)..];
        int letterIndex = 0;
        while (letterIndex < tail.Length && char.IsAsciiDigit(tail[letterIndex]))
        {
            letterIndex++;
        }

        if (letterIndex == 0 || letterIndex >= tail.Length - 1)
        {
            return false;
        }

        if (!TryParseNumber(span[..firstDot], out int major)
            || !TryParseNumber(rest[..secondDot], out int minor)
            || !TryParseNumber(tail[..letterIndex], out int patch)
            || !TryParseStream(tail[letterIndex], out ReleaseStream stream)
            || !TryParseNumber(tail[(letterIndex + 1)..], out int revision))
        {
            return false;
        }

        version = new EditorVersion(major, minor, patch, stream, revision);
        return true;
    }

    /// <summary>
    /// Compares this version with another: by major, minor and patch, then stream
    /// (experimental, alpha, beta, final, patch), then revision.
    /// </summary>
    /// <param name="other">The version to compare with. <see langword="null"/> sorts first.</param>
    /// <returns>A negative number, zero or a positive number as this version is older than, equal to or newer than <paramref name="other"/>.</returns>
    public int CompareTo(EditorVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        int result = Major.CompareTo(other.Major);
        if (result == 0)
        {
            result = Minor.CompareTo(other.Minor);
        }

        if (result == 0)
        {
            result = Patch.CompareTo(other.Patch);
        }

        if (result == 0)
        {
            result = Stream.CompareTo(other.Stream);
        }

        if (result == 0)
        {
            result = Revision.CompareTo(other.Revision);
        }

        return result;
    }

    /// <summary>
    /// Returns the version in Unity's form, such as <c>6000.3.27f2</c>.
    /// </summary>
    /// <returns>The version text.</returns>
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}{StreamLetter(Stream)}{Revision}");
    }

    private static int Compare(EditorVersion? left, EditorVersion? right)
    {
        if (left is null)
        {
            return right is null ? 0 : -1;
        }

        return left.CompareTo(right);
    }

    private static bool TryParseNumber(ReadOnlySpan<char> digits, out int value)
    {
        value = 0;
        foreach (char c in digits)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseStream(char letter, out ReleaseStream stream)
    {
        switch (letter)
        {
            case 'x':
                stream = ReleaseStream.Experimental;
                return true;
            case 'a':
                stream = ReleaseStream.Alpha;
                return true;
            case 'b':
                stream = ReleaseStream.Beta;
                return true;
            case 'f':
                stream = ReleaseStream.Final;
                return true;
            case 'p':
                stream = ReleaseStream.Patch;
                return true;
            default:
                stream = default;
                return false;
        }
    }

    private static char StreamLetter(ReleaseStream stream)
    {
        return stream switch
        {
            ReleaseStream.Experimental => 'x',
            ReleaseStream.Alpha => 'a',
            ReleaseStream.Beta => 'b',
            ReleaseStream.Patch => 'p',
            _ => 'f',
        };
    }
}
