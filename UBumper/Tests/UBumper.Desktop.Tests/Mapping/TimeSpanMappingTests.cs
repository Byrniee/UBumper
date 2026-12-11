using UBumper.Desktop.Mapping;
using UBumper.Desktop.ViewModels.Settings;

namespace UBumper.Desktop.Tests.Mapping;

public sealed class TimeSpanMappingTests
{
    [Theory]
    [InlineData(60, "Every hour")]
    [InlineData(180, "Every 3 hours")]
    [InlineData(24 * 60, "Every day")]
    [InlineData(7 * 24 * 60, "Every 7 days")]
    [InlineData(90, "Every 1 h 30 min")]
    public void MapToPollIntervalOption_LabelsTheInterval_WhenMapped(int minutes, string expected)
    {
        // Act
        PollIntervalOption option = TimeSpan.FromMinutes(minutes).MapToPollIntervalOption();

        // Assert
        Assert.Equal(expected, option.Label);
        Assert.Equal(TimeSpan.FromMinutes(minutes), option.Interval);
    }
}
