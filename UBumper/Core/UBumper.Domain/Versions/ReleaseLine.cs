using System.Globalization;

namespace UBumper.Domain.Versions;

/// <summary>
/// A Unity release line: the Major.Minor part of an editor version, such as <c>6000.3</c> or <c>2022.3</c>.
/// Patch releases within one line are what U-Bumper moves projects between.
/// </summary>
/// <param name="Major">The major version, such as <c>6000</c> or <c>2022</c>.</param>
/// <param name="Minor">The minor version.</param>
public readonly record struct ReleaseLine(int Major, int Minor) : IComparable<ReleaseLine>
{
    /// <summary>
    /// Compares this line with another by major, then minor version.
    /// </summary>
    /// <param name="other">The line to compare with.</param>
    /// <returns>A negative number, zero or a positive number as this line is older than, equal to or newer than <paramref name="other"/>.</returns>
    public int CompareTo(ReleaseLine other)
    {
        int major = Major.CompareTo(other.Major);
        return major != 0 ? major : Minor.CompareTo(other.Minor);
    }

    /// <summary>
    /// Returns the line as <c>Major.Minor</c>.
    /// </summary>
    /// <returns>The line, such as <c>6000.3</c>.</returns>
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}");
    }
}
