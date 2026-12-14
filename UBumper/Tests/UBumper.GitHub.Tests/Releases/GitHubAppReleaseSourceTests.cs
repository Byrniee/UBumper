using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using UBumper.Domain.AppReleases;
using UBumper.Domain.Results;
using UBumper.GitHub.Releases;
using UBumper.GitHub.Tests.TestSupport;

namespace UBumper.GitHub.Tests.Releases;

public sealed class GitHubAppReleaseSourceTests
{
    [Fact]
    public async Task GetLatestAsync_ReturnsTheRelease_WhenGitHubAnswers()
    {
        // Arrange
        using StubHttpHandler handler = new(
            HttpStatusCode.OK,
            """{"tag_name":"v1.1.0","body":"### Added","html_url":"https://github.com/Byrniee/UBumper/releases/tag/v1.1.0","published_at":"2026-12-14T08:29:30Z"}""");

        // Act
        OperationResult<AppRelease> result = await GetAsync(handler);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new AppVersion(1, 1, 0), result.Value.Version);
        Assert.Equal("### Added", result.Value.Notes);
        Assert.Equal("U-Bumper", handler.UserAgent);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "{}")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, """{"tag_name":"v1.1.0","html_url":"file:///c:/evil.exe"}""")]
    public async Task GetLatestAsync_Fails_WhenTheAnswerIsNoUse(HttpStatusCode status, string body)
    {
        // Arrange
        using StubHttpHandler handler = new(status, body);

        // Act
        OperationResult<AppRelease> result = await GetAsync(handler);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task GetLatestAsync_Fails_WhenThereIsNoNetwork()
    {
        // Arrange
        using StubHttpHandler handler = new(HttpStatusCode.OK, failure: new HttpRequestException("offline"));

        // Act
        OperationResult<AppRelease> result = await GetAsync(handler);

        // Assert
        Assert.False(result.IsSuccess);
    }

    private static async Task<OperationResult<AppRelease>> GetAsync(StubHttpHandler handler)
    {
        using HttpClient client = new(handler, disposeHandler: false);
        GitHubAppReleaseSource source = new(client, NullLogger<GitHubAppReleaseSource>.Instance);
        return await source.GetLatestAsync(TestContext.Current.CancellationToken);
    }
}
