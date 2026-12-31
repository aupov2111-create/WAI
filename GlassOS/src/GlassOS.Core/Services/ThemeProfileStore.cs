using System.Text.Json;
using GlassOS.Core.Themes;

namespace GlassOS.Core.Services;

public sealed class ThemeProfileStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlassOS", "Themes");

    public string Save(ThemeProfile profile)
    {
        Directory.CreateDirectory(DirectoryPath);
        var safeName = string.Concat(profile.Name.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-'));
        var path = Path.Combine(DirectoryPath, $"{safeName}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(profile, Options));
        return path;
    }

    public ThemeProfile? LoadLatest()
    {
        if (!Directory.Exists(DirectoryPath)) return null;
        var path = Directory.GetFiles(DirectoryPath, "*.json")
            .OrderByDescending(File.GetCreationTimeUtc)
            .FirstOrDefault();
        return path is null ? null : JsonSerializer.Deserialize<ThemeProfile>(File.ReadAllText(path), Options);
    }
}
