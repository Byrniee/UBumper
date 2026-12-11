using UBumper.Abstractions.Updates.CheckForUpdates;
using UBumper.Domain.Projects;
using UBumper.Domain.Releases;
using UBumper.Domain.Versions;

namespace UBumper.Desktop.Tests.TestSupport;

/// <summary>
/// Builds update-check results for tests.
/// </summary>
internal static class TestData
{
    public static readonly DateTimeOffset ReleaseDate = new(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);

    public static EditorVersion V(string version)
    {
        return EditorVersion.Parse(version);
    }

    public static UnityProject Project(string title, string version = "6000.3.27f2")
    {
        return new UnityProject(title, "C:/projects/" + title, V(version), null, "x86_64", null, false);
    }

    public static PatchUpdate Update(string target, params string[] projects)
    {
        EditorVersion version = V(target);
        return new PatchUpdate(
            version.ReleaseLine,
            version,
            new ReleaseInfo(version, "abc123", "LTS", ReleaseDate, null),
            projects.Select(title => Project(title)).ToList(),
            IsTargetInstalled: false);
    }

    public static MinorReleaseNotice Minor(string version, string newestInUse = "6000.3")
    {
        ReleaseLine.TryParse(newestInUse, out ReleaseLine line);
        EditorVersion parsed = V(version);
        return new MinorReleaseNotice(parsed.ReleaseLine, parsed, line);
    }

    public static CheckForUpdatesResponse Response(IReadOnlyList<PatchUpdate>? updates = null, IReadOnlyList<MinorReleaseNotice>? minors = null, IReadOnlyList<UpdateCheckProblem>? problems = null)
    {
        return new CheckForUpdatesResponse(updates ?? [], minors ?? [], problems ?? [], []);
    }
}
