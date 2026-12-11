using UBumper.Domain.Versions;

namespace UBumper.Domain.Tests.Versions;

public sealed class ReleaseLineTests
{
    [Theory]
    [InlineData(2022, 3, 6000, 0)]
    [InlineData(6000, 3, 6000, 4)]
    [InlineData(6000, 9, 6000, 10)]
    public void CompareTo_OrdersOlderFirst_WhenLinesDiffer(int olderMajor, int olderMinor, int newerMajor, int newerMinor)
    {
        // Arrange
        ReleaseLine older = new(olderMajor, olderMinor);
        ReleaseLine newer = new(newerMajor, newerMinor);

        // Act / Assert
        Assert.True(older.CompareTo(newer) < 0);
        Assert.True(newer.CompareTo(older) > 0);
        Assert.Equal(0, older.CompareTo(new ReleaseLine(olderMajor, olderMinor)));
    }

    [Theory]
    [InlineData("6000.3", 6000, 3)]
    [InlineData(" 2022.10 ", 2022, 10)]
    public void TryParse_ReturnsTheLine_WhenTheTextIsMajorDotMinor(string text, int major, int minor)
    {
        // Act
        bool parsed = ReleaseLine.TryParse(text, out ReleaseLine line);

        // Assert
        Assert.True(parsed);
        Assert.Equal(new ReleaseLine(major, minor), line);
        Assert.Equal(text.Trim(), line.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("6000")]
    [InlineData("6000.3.1")]
    [InlineData("6000.x")]
    [InlineData("-1.3")]
    public void TryParse_Fails_WhenTheTextIsNotMajorDotMinor(string? text)
    {
        // Act
        bool parsed = ReleaseLine.TryParse(text, out _);

        // Assert
        Assert.False(parsed);
    }
}
