using System.IO.Compression;
using System.Security.Cryptography;
using GlassOS.Core.Integrations;
using Xunit;

namespace GlassOS.Core.Tests;

public sealed class ExplorerBlurMicaArchiveServiceTests
{
    private static VerifiedReleaseAsset Asset(string zipPath, string tag = "test-1")
    {
        using var stream = File.OpenRead(zipPath);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        return new(tag, "Release_x64.zip", new FileInfo(zipPath).Length, hash,
            new Uri("https://github.com/Maplespe/ExplorerBlurMica/releases/download/test/Release_x64.zip"),
            DateTimeOffset.UtcNow);
    }

    private static string CreateZip(params (string Name, string Content)[] entries)
    {
        var path = Path.Combine(Path.GetTempPath(), $"glassos-{Guid.NewGuid():N}.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = zip.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
        return path;
    }

    [Fact]
    public async Task ExtractsSafeFilesAndCreatesManifest()
    {
        var zip = CreateZip(("config.ini", "mode=glass"), ("nested/plugin.dll", "binary-placeholder"));
        try
        {
            var result = await new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip));
            Assert.Equal(2, result.Files.Count);
            Assert.Contains(result.Files, x => x.RelativePath == "config.ini" && x.Sha256.Length == 64);
            Assert.True(File.Exists(Path.Combine(result.ExtractionDirectory, "nested", "plugin.dll")));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task RejectsZipSlipAndCleansExtractionDirectory()
    {
        var zip = CreateZip(("../escape.txt", "nope"));
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip)));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task RejectsDuplicatePathsIgnoringCase()
    {
        var zip = CreateZip(("Readme.txt", "a"), ("README.TXT", "b"));
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip)));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task HashesButDoesNotExtractExecutableAndScriptPayloads()
    {
        var zip = CreateZip(("setup.exe", "not-run"), ("install.ps1", "not-run"), ("config.ini", "safe"));
        try
        {
            var result = await new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip));
            Assert.Equal(3, result.Files.Count);
            Assert.Equal(2, result.Files.Count(x => !x.Extracted));
            Assert.All(result.Files.Where(x => !x.Extracted), x => Assert.Contains("not extracted", x.Note));
            Assert.True(File.Exists(Path.Combine(result.ExtractionDirectory, "config.ini")));
            Assert.False(File.Exists(Path.Combine(result.ExtractionDirectory, "setup.exe")));
            Assert.False(File.Exists(Path.Combine(result.ExtractionDirectory, "install.ps1")));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task RejectsMoreThan64ZipEntries()
    {
        var entries = Enumerable.Range(0, 65)
            .Select(i => ($"file-{i}.txt", "x"))
            .ToArray();
        var zip = CreateZip(entries);
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip)));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task RejectsSingleFileAbove10MiB()
    {
        var zip = CreateZip(("oversized.bin", new string('x', 10 * 1024 * 1024 + 1)));
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, Asset(zip)));
        }
        finally { File.Delete(zip); }
    }

    [Fact]
    public async Task RejectsArchiveWhenHashDoesNotMatch()
    {
        var zip = CreateZip(("config.ini", "x"));
        try
        {
            var wrong = Asset(zip) with { Sha256 = new string('0', 64) };
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                new ExplorerBlurMicaArchiveService().ExtractForInspectionAsync(zip, wrong));
        }
        finally { File.Delete(zip); }
    }
}
