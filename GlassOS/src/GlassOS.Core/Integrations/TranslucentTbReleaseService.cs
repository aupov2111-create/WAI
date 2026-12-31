using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace GlassOS.Core.Integrations;

public sealed class TranslucentTbReleaseService
{
    private const string ApiUrl = "https://api.github.com/repos/TranslucentTB/TranslucentTB/releases/latest";
    private const long MaxDownloadBytes = 10 * 1024 * 1024;
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GlassOS", "0.3"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public async Task<ReleaseVerificationResult> CheckLatestAsync(CancellationToken cancellationToken = default)
    {
        using var response = await Client.GetAsync(ApiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        return ValidateReleaseMetadata(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    public async Task<string> DownloadVerifiedArchiveAsync(
        VerifiedReleaseAsset asset,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (asset.AssetName != "TranslucentTB-portable-x64.zip"
            || asset.DownloadUri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(asset.DownloadUri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            || !asset.DownloadUri.AbsolutePath.StartsWith("/TranslucentTB/TranslucentTB/releases/download/", StringComparison.Ordinal)
            || asset.SizeBytes <= 0 || asset.SizeBytes > MaxDownloadBytes
            || asset.Sha256.Length != 64 || !asset.Sha256.All(Uri.IsHexDigit))
            throw new InvalidOperationException("The TranslucentTB release asset did not pass the staging policy.");

        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassOS", "Staging");
        Directory.CreateDirectory(directory);
        var safeTag = string.Concat(asset.Tag.Where(char.IsLetterOrDigit).Take(24));
        var destination = Path.Combine(directory, $"TranslucentTB-{safeTag}-x64.zip");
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
                    if (total > asset.SizeBytes || total > MaxDownloadBytes)
                        throw new InvalidDataException("The download exceeded its published or configured size limit.");
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
                await output.FlushAsync(cancellationToken);
                if (total != asset.SizeBytes)
                    throw new InvalidDataException("The downloaded file size does not match the official release metadata.");
            }

            await using var verify = File.OpenRead(temporary);
            var actual = await SHA256.HashDataAsync(verify, cancellationToken);
            if (!CryptographicOperations.FixedTimeEquals(actual, Convert.FromHexString(asset.Sha256)))
                throw new InvalidDataException("The downloaded archive SHA-256 does not match the official release digest.");

            File.Move(temporary, destination, overwrite: true);
            return destination;
        }
        catch
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            throw;
        }
    }

    public static ReleaseVerificationResult ValidateReleaseMetadata(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var draft = root.TryGetProperty("draft", out var draftElement) && draftElement.GetBoolean();
        var prerelease = root.TryGetProperty("prerelease", out var preElement) && preElement.GetBoolean();
        var author = ReadString(root, "author", "login");
        var tag = ReadString(root, "tag_name");
        var publishedText = ReadString(root, "published_at");

        if (draft || prerelease || !string.Equals(author, "sylveon", StringComparison.Ordinal))
            return new(false, "Release provenance could not be verified.", null);
        if (!DateTimeOffset.TryParse(publishedText, out var publishedAt) || string.IsNullOrWhiteSpace(tag))
            return new(false, "Release metadata is incomplete.", null);
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return new(false, "The release does not expose a valid asset list.", null);

        foreach (var asset in assets.EnumerateArray())
        {
            if (!string.Equals(ReadString(asset, "name"), "TranslucentTB-portable-x64.zip", StringComparison.Ordinal))
                continue;
            var size = asset.TryGetProperty("size", out var sizeElement) && sizeElement.TryGetInt64(out var parsed) ? parsed : 0;
            var digest = ReadString(asset, "digest");
            var download = ReadString(asset, "browser_download_url");
            if (size <= 0 || size > MaxDownloadBytes || digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                return new(false, "The official x64 archive is missing a valid size or SHA-256 digest.", null);
            var hash = digest["sha256:".Length..];
            if (hash.Length != 64 || !hash.All(Uri.IsHexDigit))
                return new(false, "The published SHA-256 digest has an invalid format.", null);
            if (!Uri.TryCreate(download, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
                || !uri.AbsolutePath.StartsWith($"/TranslucentTB/TranslucentTB/releases/download/{tag}/", StringComparison.Ordinal))
                return new(false, "The asset URL does not point to this official release.", null);
            return new(true, $"Verified official TranslucentTB release {tag}.", new(tag, "TranslucentTB-portable-x64.zip", size, hash.ToLowerInvariant(), uri, publishedAt));
        }
        return new(false, "The latest official release does not contain the expected x64 portable archive.", null);
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? ReadString(JsonElement element, string parent, string property) =>
        element.TryGetProperty(parent, out var child) ? ReadString(child, property) : null;
}
