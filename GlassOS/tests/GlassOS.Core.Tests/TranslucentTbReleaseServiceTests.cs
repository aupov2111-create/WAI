using GlassOS.Core.Integrations;
using Xunit;

namespace GlassOS.Core.Tests;

public sealed class TranslucentTbReleaseServiceTests
{
    private const string ValidRelease = """
    {
      "tag_name": "2026.4",
      "draft": false,
      "prerelease": false,
      "published_at": "2026-11-25T22:28:37Z",
      "author": { "login": "sylveon" },
      "assets": [{
        "name": "TranslucentTB-portable-x64.zip",
        "size": 1814061,
        "digest": "sha256:7c0007cc1a1a1f6a3124fee3551fc3653a301d3162aeba78ed9ecf4cdd16aea3",
        "browser_download_url": "https://github.com/TranslucentTB/TranslucentTB/releases/download/2026.4/TranslucentTB-portable-x64.zip"
      }]
    }
    """;

    [Fact]
    public void AcceptsOfficialReleaseWithDigest()
    {
        var result = TranslucentTbReleaseService.ValidateReleaseMetadata(ValidRelease);
        Assert.True(result.IsVerified);
        Assert.Equal("2026.4", result.Asset?.Tag);
        Assert.Equal(64, result.Asset?.Sha256.Length);
    }

    [Fact]
    public void RejectsUnexpectedPublisher()
    {
        var result = TranslucentTbReleaseService.ValidateReleaseMetadata(ValidRelease.Replace("sylveon", "other"));
        Assert.False(result.IsVerified);
        Assert.Null(result.Asset);
    }

    [Fact]
    public void RejectsNonOfficialDownloadUrl()
    {
        var result = TranslucentTbReleaseService.ValidateReleaseMetadata(ValidRelease.Replace(
            "https://github.com/TranslucentTB/TranslucentTB/releases/download/2026.4/TranslucentTB-portable-x64.zip",
            "https://example.com/file.zip"));
        Assert.False(result.IsVerified);
    }

    [Fact]
    public void RejectsMissingDigest()
    {
        var result = TranslucentTbReleaseService.ValidateReleaseMetadata(ValidRelease.Replace(
            "\"digest\": \"sha256:7c0007cc1a1a1f6a3124fee3551fc3653a301d3162aeba78ed9ecf4cdd16aea3\",", ""));
        Assert.False(result.IsVerified);
    }

    [Fact]
    public void RejectsUnexpectedAssetName()
    {
        var result = TranslucentTbReleaseService.ValidateReleaseMetadata(ValidRelease.Replace(
            "TranslucentTB-portable-x64.zip", "other.zip"));
        Assert.False(result.IsVerified);
    }
}
