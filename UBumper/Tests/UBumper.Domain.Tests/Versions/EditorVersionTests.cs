using UBumper.Domain.Versions;

namespace UBumper.Domain.Tests.Versions;

public sealed class EditorVersionTests
{
    [Theory]
    [InlineData("6000.3.27f2", 6000, 3, 27, ReleaseStream.Final, 2)]
    [InlineData("2022.3.62f3", 2022, 3, 62, ReleaseStream.Final, 3)]
    [InlineData("6000.4.0b5", 6000, 4, 0, ReleaseStream.Beta, 5)]
    [InlineData("7000.0.0a23", 7000, 0, 0, ReleaseStream.Alpha, 23)]
    [InlineData("5.6.1p4", 5, 6, 1, ReleaseStream.Patch, 4)]
    [InlineData("2023.1.0x1", 2023, 1, 0, ReleaseStream.Experimental, 1)]
    [InlineData("  2019.4.41f2 ", 2019, 4, 41, ReleaseStream.Final, 2)]
    [InlineData("2021.3.6f1", 2021, 3, 6, ReleaseStream.Final, 1)]
    public void TryParse_ReturnsTheParts_WhenTheTextIsAUnityVersion(string text, int major, int minor, int patch, ReleaseStream stream, int revision)
    {
        // Act
        bool parsed = EditorVersion.TryParse(text, out EditorVersion? version);

        // Assert
        Assert.True(parsed);
        Assert.NotNull(version);
        Assert.Equal(major, version.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(patch, version.Patch);
        Assert.Equal(stream, version.Stream);
        Assert.Equal(revision, version.Revision);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("6000.3")]
    [InlineData("6000.3.27")]
    [InlineData("6000.3.27f")]
    [InlineData("6000.3.f2")]
    [InlineData("6000..27f2")]
    [InlineData(".3.27f2")]
    [InlineData("6000.3.27q2")]
    [InlineData("6000.3.27F2")]
    [InlineData("6000.3.27f2c1")]
    [InlineData("6000.3.27f2.1")]
    [InlineData("6.3.27f2 (22188f149405)")]
    [InlineData("-1.3.27f2")]
    [InlineData("+6000.3.27f2")]
    [InlineData("99999999999.3.27f2")]
    [InlineData("6000.3.27f-2")]
    [InlineData("latest")]
    public void TryParse_ReturnsFalse_WhenTheTextIsNotAUnityVersion(string? text)
    {
        // Act
        bool parsed = EditorVersion.TryParse(text, out EditorVersion? version);

        // Assert
        Assert.False(parsed);
        Assert.Null(version);
    }

    [Fact]
    public void Parse_Throws_WhenTheTextIsNotAUnityVersion()
    {
        // Act / Assert
        Assert.Throws<FormatException>(() => EditorVersion.Parse("6000.3"));
    }

    [Theory]
    [InlineData("6000.3.27f2")]
    [InlineData("2022.3.62f3")]
    [InlineData("6000.4.0b5")]
    [InlineData("5.6.1p4")]
    [InlineData("2023.1.0x1")]
    public void ToString_ReturnsUnityForm_WhenParsedFromIt(string text)
    {
        // Act
        string formatted = EditorVersion.Parse(text).ToString();

        // Assert
        Assert.Equal(text, formatted);
    }

    [Theory]
    [InlineData("6000.3.27f2", "6000.3.30f1")]
    [InlineData("6000.3.9f1", "6000.3.10f1")]
    [InlineData("2022.3.62f2", "2022.3.62f3")]
    [InlineData("6000.4.0b5", "6000.4.0f1")]
    [InlineData("6000.4.0a9", "6000.4.0b1")]
    [InlineData("2023.1.0x1", "2023.1.0a1")]
    [InlineData("5.6.1f1", "5.6.1p1")]
    [InlineData("2022.3.62f3", "6000.0.1f1")]
    [InlineData("6000.0.99f1", "6000.1.0f1")]
    [InlineData("6000.3.27f12", "6000.3.28f1")]
    public void CompareTo_OrdersOlderFirst_WhenVersionsDiffer(string older, string newer)
    {
        // Arrange
        EditorVersion olderVersion = EditorVersion.Parse(older);
        EditorVersion newerVersion = EditorVersion.Parse(newer);

        // Act / Assert
        Assert.True(olderVersion.CompareTo(newerVersion) < 0);
        Assert.True(newerVersion.CompareTo(olderVersion) > 0);
        Assert.True(olderVersion < newerVersion);
        Assert.True(newerVersion > olderVersion);
        Assert.True(olderVersion <= newerVersion);
        Assert.True(newerVersion >= olderVersion);
        Assert.NotEqual(olderVersion, newerVersion);
    }

    [Fact]
    public void Equals_ReturnsTrue_WhenTheVersionsAreTheSame()
    {
        // Arrange
        EditorVersion first = EditorVersion.Parse("6000.3.27f2");
        EditorVersion second = EditorVersion.Parse(" 6000.3.27f2");

        // Act / Assert
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(0, first.CompareTo(second));
        Assert.True(first <= second);
        Assert.True(first >= second);
    }

    [Fact]
    public void CompareTo_SortsNullFirst_WhenComparedWithNull()
    {
        // Arrange
        EditorVersion version = EditorVersion.Parse("6000.3.27f2");

        // Act / Assert
        Assert.True(version.CompareTo(null) > 0);
        Assert.True(version > null);
        Assert.False(version < null);
    }

    [Fact]
    public void Sort_OrdersVersionsNumerically_WhenSortedAsAList()
    {
        // Arrange
        string[] texts = ["6000.3.30f1", "6000.3.9f1", "2022.3.62f3", "6000.3.27f2", "6000.4.0b5"];
        List<EditorVersion> versions = texts
            .Select(EditorVersion.Parse)
            .ToList();

        // Act
        versions.Sort();

        // Assert
        Assert.Equal(["2022.3.62f3", "6000.3.9f1", "6000.3.27f2", "6000.3.30f1", "6000.4.0b5"], versions.Select(v => v.ToString()));
    }

    [Fact]
    public void ReleaseLine_ReturnsMajorAndMinor_WhenRead()
    {
        // Act
        ReleaseLine line = EditorVersion.Parse("6000.3.27f2").ReleaseLine;

        // Assert
        Assert.Equal(new ReleaseLine(6000, 3), line);
        Assert.Equal("6000.3", line.ToString());
        Assert.Equal(EditorVersion.Parse("6000.3.30f1").ReleaseLine, line);
        Assert.NotEqual(EditorVersion.Parse("6000.4.0f1").ReleaseLine, line);
    }

    [Fact]
    public void Constructor_Throws_WhenANumberIsNegative()
    {
        // Act / Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new EditorVersion(6000, -1, 0, ReleaseStream.Final, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EditorVersion(6000, 3, 0, (ReleaseStream)42, 1));
    }
}
