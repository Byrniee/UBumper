using System.Text;
using UBumper.Domain.Projects;
using UBumper.Domain.Results;
using UBumper.Domain.Versions;
using UBumper.UnityCli.Projects;

namespace UBumper.UnityCli.Tests.Projects;

public sealed class ProjectVersionFileTests : IDisposable
{
    private readonly string _projectPath = Path.Combine(Path.GetTempPath(), "ubumper-tests", Guid.NewGuid().ToString("N"));
    private readonly ProjectVersionFile _file = new();

    public ProjectVersionFileTests()
    {
        Directory.CreateDirectory(Path.Combine(_projectPath, "ProjectSettings"));
    }

    private string FilePath => Path.Combine(_projectPath, "ProjectSettings", "ProjectVersion.txt");

    public void Dispose()
    {
        Directory.Delete(_projectPath, recursive: true);
    }

    [Fact]
    public async Task ReadAsync_ReturnsVersionAndChangeset_WhenTheFileHasBothLines()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 6000.3.27f2\nm_EditorVersionWithRevision: 6000.3.27f2 (22188f149405)\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult<ProjectVersion> result = await _file.ReadAsync(_projectPath, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(EditorVersion.Parse("6000.3.27f2"), result.Value.Version);
        Assert.Equal("22188f149405", result.Value.Changeset);
    }

    [Fact]
    public async Task ReadAsync_ReturnsNoChangeset_WhenTheFileHasOnlyTheVersionLine()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 2019.4.25f1\r\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult<ProjectVersion> result = await _file.ReadAsync(_projectPath, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(EditorVersion.Parse("2019.4.25f1"), result.Value.Version);
        Assert.Null(result.Value.Changeset);
    }

    [Fact]
    public async Task ReadAsync_ReturnsNotFound_WhenTheFileIsMissing()
    {
        // Act
        OperationResult<ProjectVersion> result = await _file.ReadAsync(Path.Combine(_projectPath, "missing"), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }

    [Fact]
    public async Task ReadAsync_ReturnsInvalidOutput_WhenTheVersionCannotBeRead()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: banana\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult<ProjectVersion> result = await _file.ReadAsync(_projectPath, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
    }

    [Fact]
    public async Task WriteAsync_ReplacesBothLinesAndKeepsLf_WhenTheFileUsesLf()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 6000.3.27f2\nm_EditorVersionWithRevision: 6000.3.27f2 (22188f149405)\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("6000.3.30f1"), "2fdaaa454674", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            "m_EditorVersion: 6000.3.30f1\nm_EditorVersionWithRevision: 6000.3.30f1 (2fdaaa454674)\n",
            await File.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WriteAsync_KeepsCrLfAndOtherLines_WhenTheFileUsesCrLf()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "# comment\r\nm_EditorVersion: 2022.3.21f1\r\nm_EditorVersionWithRevision: 2022.3.21f1 (b1d5e4b8a7a2)\r\nm_Other: x\r\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("2022.3.62f2"), "7670c08855a9", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            "# comment\r\nm_EditorVersion: 2022.3.62f2\r\nm_EditorVersionWithRevision: 2022.3.62f2 (7670c08855a9)\r\nm_Other: x\r\n",
            await File.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WriteAsync_AddsTheRevisionLine_WhenTheFileHasOnlyTheVersionLine()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 2019.4.25f1\r\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("2019.4.41f2"), "abcdef123456", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            "m_EditorVersion: 2019.4.41f2\r\nm_EditorVersionWithRevision: 2019.4.41f2 (abcdef123456)\r\n",
            await File.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WriteAsync_AddsTheRevisionLine_WhenTheVersionLineHasNoTrailingNewline()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 2019.4.25f1", TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("2019.4.41f2"), "abcdef123456", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            "m_EditorVersion: 2019.4.41f2\nm_EditorVersionWithRevision: 2019.4.41f2 (abcdef123456)",
            await File.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WriteAsync_KeepsTheByteOrderMark_WhenTheFileHasOne()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 6000.3.27f2\n", new UTF8Encoding(true), TestContext.Current.CancellationToken);

        // Act
        await _file.WriteAsync(_projectPath, EditorVersion.Parse("6000.3.30f1"), "2fdaaa454674", TestContext.Current.CancellationToken);

        // Assert
        byte[] bytes = await File.ReadAllBytesAsync(FilePath, TestContext.Current.CancellationToken);
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal(1, Encoding.UTF8.GetString(bytes).Count(c => c == '\uFEFF'));
    }

    [Fact]
    public async Task WriteAsync_WritesNoByteOrderMark_WhenTheFileHadNone()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "m_EditorVersion: 6000.3.27f2\n", TestContext.Current.CancellationToken);

        // Act
        await _file.WriteAsync(_projectPath, EditorVersion.Parse("6000.3.30f1"), "2fdaaa454674", TestContext.Current.CancellationToken);

        // Assert
        byte[] bytes = await File.ReadAllBytesAsync(FilePath, TestContext.Current.CancellationToken);
        Assert.Equal((byte)'m', bytes[0]);
        Assert.False(File.Exists(FilePath + ".ubumper-tmp"));
    }

    [Fact]
    public async Task WriteAsync_ReturnsInvalidRequestAndLeavesTheFile_WhenTheChangesetIsNotAHash()
    {
        // Arrange
        const string original = "m_EditorVersion: 6000.3.27f2\n";
        await File.WriteAllTextAsync(FilePath, original, TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("6000.3.30f1"), "abc) (x", TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidRequest, result.Error.Kind);
        Assert.Equal(original, await File.ReadAllTextAsync(FilePath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WriteAsync_ReturnsNotFound_WhenTheFileIsMissing()
    {
        // Act
        OperationResult result = await _file.WriteAsync(Path.Combine(_projectPath, "missing"), EditorVersion.Parse("6000.3.30f1"), "2fdaaa454674", TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.NotFound, result.Error.Kind);
    }

    [Fact]
    public async Task WriteAsync_ReturnsInvalidOutput_WhenTheFileHasNoVersionLine()
    {
        // Arrange
        await File.WriteAllTextAsync(FilePath, "something else\n", TestContext.Current.CancellationToken);

        // Act
        OperationResult result = await _file.WriteAsync(_projectPath, EditorVersion.Parse("6000.3.30f1"), "2fdaaa454674", TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.InvalidOutput, result.Error.Kind);
    }
}
