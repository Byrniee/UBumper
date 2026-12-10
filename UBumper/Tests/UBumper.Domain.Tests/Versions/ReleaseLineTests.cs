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
}
