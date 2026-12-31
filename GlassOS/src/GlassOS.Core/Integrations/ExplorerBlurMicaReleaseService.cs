using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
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

    public async Task<string> DownloadVerifiedArchiveAsync(
        VerifiedReleaseAsset asset,
        CancellationToken cancellationToken = default)
    {
        if (asset.AssetName != "Release_x64.zip"
            || asset.DownloadUri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(asset.DownloadUri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            || !asset.DownloadUri.AbsolutePath.StartsWith("/Maplespe/ExplorerBlurMica/releases/download/", StringComparison.Ordinal)
            || asset.SizeBytes <= 0
            || asset.SizeBytes > 25 * 1024 * 1024
            || asset.Sha256.Length != 64
            || !asset.Sha256.All(Uri.IsHexDigit))
            throw new InvalidOperationException("The release asset did not pass the staging policy.");

        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GlassOS", "Staging");
        Directory.CreateDirectory(directory);

        var safeTag = string.Concat(asset.Tag.Where(char.IsLetterOrDigit).Take(24));
        var destination = Path.Combine(directory, $"ExplorerBlurMica-{safeTag}-x64.zip");
        var temporary = destination + ".download";

        try
        {
            using var response = await Client.GetAsync(asset.DownloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using (var input = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                long total = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    total += read;
                    if (total > asset.SizeBytes || total > 25 * 1024 * 1024)
                        throw new InvalidDataException("The downloaded archive exceeded its published or configured size limit.");
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
                await output.FlushAsync(cancellationToken);
                if (total != asset.SizeBytes)
                    throw new InvalidDataException("The downloaded archive size does not match the official release metadata.");
            }

            await using var verifyStream = File.OpenRead(temporary);
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(verifyStream, cancellationToken)).ToLowerInvariant();
            if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(actualHash),
                Convert.FromHexString(asset.Sha256)))
                throw new InvalidDataException("The downloaded archive SHA-256 does not match the official release digest.");

            File.Move(temporary, destination, overwrite: true);
            return destination;
        }
        catch
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
            throw;
        }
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
