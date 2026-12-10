using UBumper.Domain.Editors;
using UBumper.Domain.Versions;

namespace UBumper.Domain.Tests.Editors;

public sealed class PatchUpgradeTests
{
    [Theory]
    [InlineData("6000.3.27f2", "6000.3.30f1", true)]
    [InlineData("6000.3.27f2", "6000.3.27f2", false)]
    [InlineData("6000.3.27f2", "6000.3.20f1", false)]
    [InlineData("6000.3.27f2", null, false)]
    public void IsAvailable_IsTrueOnlyForANewerTarget_WhenRead(string current, string? target, bool expected)
    {
        // Arrange
        PatchUpgrade upgrade = new(EditorVersion.Parse(current), "x86_64", target is null ? null : EditorVersion.Parse(target));

        // Act / Assert
        Assert.Equal(expected, upgrade.IsAvailable);
    }
}
