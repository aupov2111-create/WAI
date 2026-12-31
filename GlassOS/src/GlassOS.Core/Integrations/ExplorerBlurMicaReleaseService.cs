using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace GlassOS.Core.Integrations;

public sealed record VerifiedReleaseAsset(
    string Tag,
    string AssetName,
    long SizeBytes,
    string Sha256,
    Uri DownloadUri,
    DateTimeOffset PublishedAt);

public sealed record ReleaseVerificationResult(
    bool IsVerified,
    string Summary,
    VerifiedReleaseAsset? Asset);

public sealed class ExplorerBlurMicaReleaseService
{
    private const string ApiUrl = "https://api.github.com/repos/Maplespe/ExplorerBlurMica/releases/latest";
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GlassOS", "0.1"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public async Task<ReleaseVerificationResult> CheckLatestAsync(CancellationToken cancellationToken = default)
    {
        using var response = await Client.GetAsync(ApiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ValidateReleaseMetadata(json);
    }

    public static ReleaseVerificationResult ValidateReleaseMetadata(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var draft = root.TryGetProperty("draft", out var draftElement) && draftElement.GetBoolean();
        var prerelease = root.TryGetProperty("prerelease", out var preElement) && preElement.GetBoolean();
        var tag = ReadString(root, "tag_name");
        var author = root.TryGetProperty("author", out var authorElement)
            ? ReadString(authorElement, "login")
            : null;
        var publishedText = ReadString(root, "published_at");
        if (draft || prerelease || !string.Equals(author, "Maplespe", StringComparison.Ordinal))
            return new(false, "Release provenance could not be verified: draft, prerelease or unexpected publisher.", null);

        if (!DateTimeOffset.TryParse(publishedText, out var publishedAt) || string.IsNullOrWhiteSpace(tag))
            return new(false, "Release metadata is incomplete.", null);

        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return new(false, "The release does not expose a valid asset list.", null);

        foreach (var asset in assets.EnumerateArray())
        {
            if (!string.Equals(ReadString(asset, "name"), "Release_x64.zip", StringComparison.Ordinal))
                continue;

            var size = asset.TryGetProperty("size", out var sizeElement) && sizeElement.TryGetInt64(out var parsedSize)
                ? parsedSize : 0;
            var digest = ReadString(asset, "digest");
            var download = ReadString(asset, "browser_download_url");

            if (size <= 0 || digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                return new(false, "The official x64 archive is missing a usable size or SHA-256 digest.", null);

            var hash = digest["sha256:".Length..];
            if (hash.Length != 64 || !hash.All(Uri.IsHexDigit))
                return new(false, "The published SHA-256 digest has an invalid format.", null);

            if (!Uri.TryCreate(download, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
                || !uri.AbsolutePath.StartsWith("/Maplespe/ExplorerBlurMica/releases/download/", StringComparison.Ordinal))
                return new(false, "The archive URL does not point to the official GitHub release path.", null);

            return new(true, $"Verified official release {tag}; SHA-256 metadata is published by the upstream release.", new(tag, "Release_x64.zip", size, hash.ToLowerInvariant(), uri, publishedAt));
        }

        return new(false, "The latest official release does not contain the expected x64 archive.", null);
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
