using System.Text.Json;

namespace GlassOS.Core.Services;

public sealed class BackupService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string BackupDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlassOS", "Backups");

    public string Save<T>(T snapshot)
    {
        Directory.CreateDirectory(BackupDirectory);
        var path = Path.Combine(BackupDirectory, $"settings-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(snapshot, Options));
        return path;
    }

    public T? Load<T>(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Backup file not found.", path);
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
    }

    public IReadOnlyList<string> ListBackups()
    {
        if (!Directory.Exists(BackupDirectory)) return Array.Empty<string>();
        return Directory.GetFiles(BackupDirectory, "settings-*.json")
            .OrderByDescending(File.GetCreationTimeUtc)
            .ToArray();
    }
}
