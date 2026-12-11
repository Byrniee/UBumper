using UBumper.Domain.Preferences;

namespace UBumper.Domain.Tests.Preferences;

public sealed class UserPreferencesTests
{
    [Fact]
    public void Default_MatchesTheDocumentedDefaults_WhenNothingWasSaved()
    {
        // Act
        UserPreferences defaults = UserPreferences.Default;

        // Assert
        Assert.Equal(TimeSpan.FromHours(6), defaults.PollInterval);
        Assert.True(defaults.RemoveOldEditors);
        Assert.Equal(UpgradeMode.Quick, defaults.DefaultUpgradeMode);
        Assert.False(defaults.StartAtLogin);
        Assert.True(defaults.NotifyAboutMinorReleases);
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    [InlineData(7 * 24 * 60, true)]
    [InlineData((7 * 24 * 60) + 1, false)]
    public void IsValidPollInterval_AcceptsOneHourToSevenDays_WhenGivenAnInterval(int minutes, bool expected)
    {
        // Act
        bool valid = UserPreferences.IsValidPollInterval(TimeSpan.FromMinutes(minutes));

        // Assert
        Assert.Equal(expected, valid);
    }
}
