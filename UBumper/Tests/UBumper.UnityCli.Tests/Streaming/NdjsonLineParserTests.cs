using UBumper.UnityCli.Json;
using UBumper.UnityCli.Streaming;

namespace UBumper.UnityCli.Tests.Streaming;

public sealed class NdjsonLineParserTests
{
    [Fact]
    public void TryParse_ReadsAProgressFrame_WhenTheLineIsOne()
    {
        // Arrange
        string line = """{"type":"progress","pct":27,"msg":"Downloading 6000.3.30f1-x86_64...","phase":"download"}""";

        // Act
        bool parsed = NdjsonLineParser.TryParse(line, out NdjsonFrameDto? frame);

        // Assert
        Assert.True(parsed);
        Assert.Equal("progress", frame!.Type);
        Assert.Equal(27, frame.Pct);
        Assert.Equal("download", frame.Phase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Adding module android as dependency of android-sdk-ndk-tools.")]
    [InlineData("{ not json")]
    [InlineData("""{"pct":5}""")]
    public void TryParse_IgnoresTheLine_WhenItIsNotATypedFrame(string line)
    {
        // Act
        bool parsed = NdjsonLineParser.TryParse(line, out NdjsonFrameDto? frame);

        // Assert
        Assert.False(parsed);
        Assert.Null(frame);
    }
}
