using UBumper.Domain.AppReleases;

namespace UBumper.Domain.Tests.AppReleases;

public sealed class AppVersionTests
{
    [Theory]
    [InlineData("1.0.0", "1.0.1")]
    [InlineData("1.9.0", "1.10.0")]
    [InlineData("1.99.99", "2.0.0")]
    [InlineData("1.0.0", "1.1.0-dev")]
    [InlineData("1.1.0-dev", "1.1.0")]
    [InlineData("1.1.0-beta.2", "1.1.0-beta.10")]
    [InlineData("1.1.0-beta", "1.1.0-beta.1")]
    public void CompareTo_OrdersAsSemanticVersioningDoes_WhenTheFirstIsOlder(string older, string newer)
    {
        // Arrange
        Assert.True(AppVersion.TryParse(older, out AppVersion? first));
        Assert.True(AppVersion.TryParse(newer, out AppVersion? second));

        // Act and Assert
        Assert.True(first < second);
        Assert.True(second > first);
        Assert.False(first >= second);
    }

    [Theory]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("1.1.0-dev+2fbef19", "1.1.0-dev")]
    public void TryParse_DropsTheTagPrefixAndBuildMetadata_WhenTheyArePresent(string text, string expected)
    {
        // Act
        bool parsed = AppVersion.TryParse(text, out AppVersion? version);

        // Assert
        Assert.True(parsed);
        Assert.Equal(expected, version!.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("1.2.x")]
    [InlineData("1.2.3-")]
    public void TryParse_Fails_WhenTheTextIsNotAVersion(string? text)
    {
        // Act
        bool parsed = AppVersion.TryParse(text, out AppVersion? version);

        // Assert
        Assert.False(parsed);
        Assert.Null(version);
    }
}
