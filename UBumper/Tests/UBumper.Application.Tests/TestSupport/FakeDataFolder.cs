using UBumper.Abstractions.Platform;

namespace UBumper.Application.Tests.TestSupport;

/// <summary>
/// A data folder whose override flag a test sets; not overridden by default.
/// </summary>
internal sealed class FakeDataFolder : IDataFolder
{
    public string Path { get; set; } = "/home/test/.config/ubumper";

    public bool IsOverridden { get; set; }
}
