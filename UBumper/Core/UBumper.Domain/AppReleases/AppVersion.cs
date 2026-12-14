using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace UBumper.Domain.AppReleases;

/// <summary>
/// A version of U-Bumper itself, ordered as Semantic Versioning orders them: <c>1.0.0</c> comes before
/// <c>1.1.0-dev</c>, which comes before <c>1.1.0</c>.
/// </summary>
/// <param name="Major">The major number.</param>
/// <param name="Minor">The minor number.</param>
/// <param name="Patch">The patch number.</param>
/// <param name="PreRelease">The pre-release label, such as <c>beta.1</c>; <see langword="null"/> for a final release.</param>
public sealed record AppVersion(int Major, int Minor, int Patch, string? PreRelease = null) : IComparable<AppVersion>
{
    /// <summary>
    /// Gets whether one version comes before another.
    /// </summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is older.</returns>
    public static bool operator <(AppVersion left, AppVersion right)
    {
        ArgumentNullException.ThrowIfNull(left);
        return left.CompareTo(right) < 0;
    }

    /// <summary>
    /// Gets whether one version comes after another.
    /// </summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is newer.</returns>
    public static bool operator >(AppVersion left, AppVersion right)
    {
        ArgumentNullException.ThrowIfNull(left);
        return left.CompareTo(right) > 0;
    }

    /// <summary>
    /// Gets whether one version is the same as another or comes before it.
    /// </summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is not newer.</returns>
    public static bool operator <=(AppVersion left, AppVersion right)
    {
        return !(left > right);
    }

    /// <summary>
    /// Gets whether one version is the same as another or comes after it.
    /// </summary>
    /// <param name="left">The first version.</param>
    /// <param name="right">The second version.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is not older.</returns>
    public static bool operator >=(AppVersion left, AppVersion right)
    {
        return !(left < right);
    }

    /// <summary>
    /// Reads a version such as <c>1.2.3</c>, <c>v1.2.3</c> (a release tag) or <c>1.2.3-beta.1+abc123</c>. Build
    /// metadata after <c>+</c> is ignored.
    /// </summary>
    /// <param name="text">The text to read.</param>
    /// <param name="version">The version, when the text is one.</param>
    /// <returns><see langword="true"/> when the text is a version.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out AppVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string rest = text.Trim();
        if (rest[0] is 'v' or 'V')
        {
            rest = rest[1..];
        }

        rest = rest.Split('+')[0];
        int hyphen = rest.IndexOf('-', StringComparison.Ordinal);
        string? preRelease = hyphen >= 0 ? rest[(hyphen + 1)..] : null;
        string[] numbers = (hyphen >= 0 ? rest[..hyphen] : rest).Split('.');
        if (numbers.Length != 3 || preRelease is { Length: 0 })
        {
            return false;
        }

        if (!TryParseNumber(numbers[0], out int major)
            || !TryParseNumber(numbers[1], out int minor)
            || !TryParseNumber(numbers[2], out int patch))
        {
            return false;
        }

        version = new AppVersion(major, minor, patch, preRelease);
        return true;
    }

    /// <inheritdoc />
    public int CompareTo(AppVersion? other)
    {
        if (other is null)
        {
            return 1;
        }

        int numbers = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (numbers != 0)
        {
            return numbers;
        }

        if (PreRelease is null || other.PreRelease is null)
        {
            // A final release comes after its pre-releases.
            return (PreRelease is null ? 1 : 0) - (other.PreRelease is null ? 1 : 0);
        }

        return ComparePreReleases(PreRelease, other.PreRelease);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        string numbers = string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");
        return PreRelease is null ? numbers : numbers + "-" + PreRelease;
    }

    private static bool TryParseNumber(string text, out int number)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }

    private static int ComparePreReleases(string left, string right)
    {
        string[] leftParts = left.Split('.');
        string[] rightParts = right.Split('.');
        for (int index = 0; index < Math.Min(leftParts.Length, rightParts.Length); index++)
        {
            bool leftIsNumber = TryParseNumber(leftParts[index], out int leftNumber);
            bool rightIsNumber = TryParseNumber(rightParts[index], out int rightNumber);
            int result = (leftIsNumber, rightIsNumber) switch
            {
                (true, true) => leftNumber.CompareTo(rightNumber),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(leftParts[index], rightParts[index]),
            };
            if (result != 0)
            {
                return result;
            }
        }

        return leftParts.Length.CompareTo(rightParts.Length);
    }
}
