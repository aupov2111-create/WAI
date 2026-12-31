using GlassOS.Core.Integrations;
using Xunit;

namespace GlassOS.Core.Tests;

public sealed class ExplorerBlurMicaReleaseServiceTests
{
    private const string ValidRelease = """
    {
      "tag_name": "2.1.0",
      "draft": false,
      "prerelease": false,
      "published_at": "2026-10-12T02:04:18Z",
      "author": { "login": "Maplespe" },
      "assets": [{
        "name": "Release_x64.zip",
        "size": 280822,
        "digest": "sha256:71f678c2356a11a18f9b1e3935d64e035c4f3db71ecf76ff3d27878694f358d5",
        "browser_download_url": "https://github.com/Maplespe/ExplorerBlurMica/releases/download/2.1.0/Release_x64.zip"
      }]
    }
    """;

    [Fact]
    public void AcceptsOfficialReleaseWithSha256()
    {
        var result = ExplorerBlurMicaReleaseService.ValidateReleaseMetadata(ValidRelease);

        Assert.True(result.IsVerified);
        Assert.Equal("2.1.0", result.Asset?.Tag);
        Assert.Equal(64, result.Asset?.Sha256.Length);
        Assert.Equal("github.com", result.Asset?.DownloadUri.Host);
    }

    [Fact]
    public void RejectsUnexpectedPublisher()
    {
        var json = ValidRelease.Replace("Maplespe", "someone-else");
        var result = ExplorerBlurMicaReleaseService.ValidateReleaseMetadata(json);

        Assert.False(result.IsVerified);
        Assert.Null(result.Asset);
    }

    [Fact]
    public void RejectsNonGithubDownloadUrl()
    {
        var json = ValidRelease.Replace(
            "https://github.com/Maplespe/ExplorerBlurMica/releases/download/2.1.0/Release_x64.zip",
            "https://example.com/Release_x64.zip");
        var result = ExplorerBlurMicaReleaseService.ValidateReleaseMetadata(json);

        Assert.False(result.IsVerified);
    }

    [Fact]
    public void RejectsMissingDigest()
    {
        var json = ValidRelease.Replace(
            "\"digest\": \"sha256:71f678c2356a11a18f9b1e3935d64e035c4f3db71ecf76ff3d27878694f358d5\",",
            "");
        var result = ExplorerBlurMicaReleaseService.ValidateReleaseMetadata(json);

        Assert.False(result.IsVerified);
    }
}
