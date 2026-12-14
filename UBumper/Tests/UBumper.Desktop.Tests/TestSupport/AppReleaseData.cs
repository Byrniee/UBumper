using UBumper.Abstractions.Updates.CheckForAppRelease;
using UBumper.Domain.AppReleases;

namespace UBumper.Desktop.Tests.TestSupport;

internal static class AppReleaseData
{
    public static AvailableAppRelease Release(int minor = 1, string notes = "### Added\n\n- Something new.")
    {
        return new AvailableAppRelease(
            new AppVersion(1, minor, 0),
            new AppVersion(1, 0, 0),
            notes,
            new Uri($"https://github.com/Byrniee/UBumper/releases/tag/v1.{minor}.0"),
            new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
    }
}
