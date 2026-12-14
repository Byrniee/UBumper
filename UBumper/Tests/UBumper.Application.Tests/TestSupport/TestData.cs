using UBumper.Domain.Editors;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Versions;

namespace UBumper.Application.Tests.TestSupport;

/// <summary>
/// Short ways to build domain values in tests.
/// </summary>
internal static class TestData
{
    public static EditorVersion V(string version)
    {
        return EditorVersion.Parse(version);
    }

    public static UnityProject Project(string title, string version, DateTimeOffset? lastModified = null)
    {
        return new UnityProject(title, $"C:/Projects/{title}", V(version), null, "x86_64", lastModified, false);
    }

    public static PatchUpgrade Upgrade(string current, string? target)
    {
        return new PatchUpgrade(V(current), "x86_64", target is null ? null : V(target));
    }

    public static ReleaseSummary Release(string version)
    {
        return new ReleaseSummary(V(version), "x86_64", "LTS", true, false);
    }

    public static ReleaseInfo Info(EditorVersion version)
    {
        return new ReleaseInfo(version, "abcdef123456", "LTS", null, null);
    }
}
