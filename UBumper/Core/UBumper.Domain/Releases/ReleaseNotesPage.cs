using UBumper.Domain.Versions;

namespace UBumper.Domain.Releases;

/// <summary>
/// Unity's public release notes page for an editor version.
/// </summary>
public static class ReleaseNotesPage
{
    /// <summary>
    /// The address the version is appended to.
    /// </summary>
    public const string BaseAddress = "https://unity.com/releases/editor/whats-new/";

    /// <summary>
    /// Gets the release notes page for a version, such as
    /// <c>https://unity.com/releases/editor/whats-new/6000.3.30f1</c>.
    /// </summary>
    /// <param name="version">The editor version.</param>
    /// <returns>The page's address.</returns>
    public static Uri For(EditorVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return new Uri(BaseAddress + version);
    }
}
