using System.IO.Compression;
using System.Security.Cryptography;

namespace GlassOS.Core.Integrations;

public sealed record StagedArchiveFile(string RelativePath, long SizeBytes, string Sha256, bool Extracted = true, string? Note = null);
public sealed record ArchiveInspectionResult(string ExtractionDirectory, IReadOnlyList<StagedArchiveFile> Files);

public sealed class ExplorerBlurMicaArchiveService
{
    private const int MaxFiles = 64;
    private const long MaxEntryBytes = 10 * 1024 * 1024;
    private const long MaxTotalBytes = 20 * 1024 * 1024;
    private const long MaxArchiveBytes = 25 * 1024 * 1024;
    private static readonly HashSet<string> ForbiddenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".scr", ".msi", ".bat", ".cmd", ".ps1", ".psm1",
        ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta",
        ".reg", ".lnk", ".url", ".msix", ".appx", ".appxbundle", ".msixbundle", ".msp", ".mst"
    };

    public async Task<ArchiveInspectionResult> ExtractForInspectionAsync(
        string archivePath,
        VerifiedReleaseAsset asset,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        var info = new FileInfo(archivePath);
        if (!info.Exists || info.Length <= 0 || info.Length > MaxArchiveBytes)
            throw new InvalidDataException("The staged archive is missing, empty or larger than 25 MiB.");

        await using (var verify = File.OpenRead(archivePath))
        {
            var actual = await SHA256.HashDataAsync(verify, cancellationToken);
            var expected = Convert.FromHexString(asset.Sha256);
            if (!CryptographicOperations.FixedTimeEquals(actual, expected))
                throw new InvalidDataException("The staged archive no longer matches the verified upstream SHA-256.");
        }

        var tag = new string(asset.Tag.Where(char.IsLetterOrDigit).Take(24).ToArray());
        if (string.IsNullOrWhiteSpace(tag))
            throw new InvalidDataException("The release tag is not a safe directory name.");

        var stagingRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GlassOS", "Staging", "ExplorerBlurMica");
        Directory.CreateDirectory(stagingRoot);
        var uniqueFolder = $"{tag}-{asset.Sha256[..8]}-{Guid.NewGuid():N}"[..(tag.Length + 1 + 8 + 1 + 8)];
        var rootFull = Path.GetFullPath(Path.Combine(stagingRoot, uniqueFolder));
        EnsureInside(stagingRoot, rootFull);
        Directory.CreateDirectory(rootFull);

        var manifest = new List<StagedArchiveFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long totalBytes = 0;

        try
        {
            using var archive = ZipFile.OpenRead(archivePath);
            if (archive.Entries.Count == 0 || archive.Entries.Count > MaxFiles)
                throw new InvalidDataException($"Archive must contain between 1 and {MaxFiles} entries.");

            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var raw = entry.FullName.Replace('\\', '/');
                if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith('/') || raw.Contains(':')
                    || raw.Split('/').Any(part => part == ".." || part == "."))
                    throw new InvalidDataException($"Unsafe archive path: {entry.FullName}");

                var isDirectory = raw.EndsWith('/');
                var relative = isDirectory ? raw.TrimEnd('/') : raw;
                if (relative.Length == 0) continue;
                if (!seen.Add(relative))
                    throw new InvalidDataException($"Duplicate archive path: {relative}");

                var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
                var windowsAttributes = entry.ExternalAttributes & 0xFFFF;
                if (unixType == 0xA000 || (windowsAttributes & 0x400) != 0)
                    throw new InvalidDataException($"Links and reparse points are not allowed: {relative}");

                var destination = Path.GetFullPath(Path.Combine(rootFull,
                    relative.Replace('/', Path.DirectorySeparatorChar)));
                EnsureInside(rootFull, destination);

                if (isDirectory)
                {
                    Directory.CreateDirectory(destination);
                    continue;
                }

                if (entry.Length < 0 || entry.Length > MaxEntryBytes)
                    throw new InvalidDataException($"Entry exceeds the 10 MiB limit: {relative}");
                totalBytes = checked(totalBytes + entry.Length);
                if (totalBytes > MaxTotalBytes)
                    throw new InvalidDataException("Archive exceeds the 20 MiB expanded-content limit.");

                var blockedPayload = ForbiddenExtensions.Contains(Path.GetExtension(relative));
                if (blockedPayload)
                {
                    await using var blockedInput = entry.Open();
                    using var blockedHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var blockedBuffer = new byte[81920];
                    long blockedBytes = 0;
                    int blockedRead;
                    while ((blockedRead = await blockedInput.ReadAsync(blockedBuffer, cancellationToken)) > 0)
                    {
                        blockedBytes += blockedRead;
                        if (blockedBytes > entry.Length || blockedBytes > MaxEntryBytes)
                            throw new InvalidDataException($"Blocked entry expanded beyond its declared size: {relative}");
                        blockedHash.AppendData(blockedBuffer, 0, blockedRead);
                    }
                    if (blockedBytes != entry.Length)
                        throw new InvalidDataException($"Blocked entry size did not match its ZIP metadata: {relative}");
                    manifest.Add(new(relative, blockedBytes,
                        Convert.ToHexString(blockedHash.GetHashAndReset()).ToLowerInvariant(),
                        false, "Executable, script, registry-import or shortcut payload was hashed but not extracted."));
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                await using var input = entry.Open();
                await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var buffer = new byte[81920];
                long written = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    written += read;
                    if (written > entry.Length || written > MaxEntryBytes)
                        throw new InvalidDataException($"Entry expanded beyond its declared size: {relative}");
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
                if (written != entry.Length)
                    throw new InvalidDataException($"Entry size did not match its ZIP metadata: {relative}");

                manifest.Add(new(relative, written, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()));
            }

            return new(rootFull, manifest);
        }
        catch
        {
            if (Directory.Exists(rootFull))
                Directory.Delete(rootFull, recursive: true);
            throw;
        }
    }

    private static void EnsureInside(string root, string candidate)
    {
        var rootPath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(candidate);
        if (!full.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Archive path resolves outside the extraction directory.");
    }
}
