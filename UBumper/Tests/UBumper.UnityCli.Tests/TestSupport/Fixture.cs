namespace UBumper.UnityCli.Tests.TestSupport;

/// <summary>
/// Reads the recorded CLI output in the Fixtures folder.
/// </summary>
internal static class Fixture
{
    public static string Read(string name)
    {
        return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
    }
}
