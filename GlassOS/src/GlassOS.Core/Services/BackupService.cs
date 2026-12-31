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
        var fileName = $"settings-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json";
        var path = Path.Combine(BackupDirectory, fileName);
        var temporaryPath = path + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(snapshot, Options));
            File.Move(temporaryPath, path);
            return path;
        }
        catch
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            throw;
        }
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
