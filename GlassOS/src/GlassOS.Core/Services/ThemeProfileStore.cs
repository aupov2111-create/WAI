using System.Text.Json;
using System.Text.RegularExpressions;
using GlassOS.Core.Themes;

namespace GlassOS.Core.Services;

/// <summary>Stores portable JSON theme profiles with bounded, fail-closed validation.</summary>
public sealed class ThemeProfileStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private static readonly Regex ColorPattern = new("^#(?:[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$", RegexOptions.Compiled);
    private const int MaximumProfileBytes = 64 * 1024;

    public string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlassOS", "Themes");

    public string Save(ThemeProfile profile)
    {
        Validate(profile);
        Directory.CreateDirectory(DirectoryPath);
        var safeName = string.Concat(profile.Name.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '-'));
        var path = Path.Combine(DirectoryPath, $"{safeName}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(profile, Options));
        return path;
    }

    public void Export(ThemeProfile profile, string path)
    {
        Validate(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var json = JsonSerializer.Serialize(profile, Options);
        if (System.Text.Encoding.UTF8.GetByteCount(json) > MaximumProfileBytes)
            throw new InvalidDataException("The theme profile exceeds the size limit.");
        File.WriteAllText(path, json);
    }

    public ThemeProfile Import(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var info = new FileInfo(path);
        if (!info.Exists) throw new FileNotFoundException("Theme profile file was not found.", path);
        if (info.Length <= 0 || info.Length > MaximumProfileBytes)
            throw new InvalidDataException("Theme profile file must be between 1 byte and 64 KB.");
        var profile = JsonSerializer.Deserialize<ThemeProfile>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("The selected file does not contain a theme profile.");
        Validate(profile);
        return profile;
    }

    public ThemeProfile? LoadLatest()
    {
        if (!Directory.Exists(DirectoryPath)) return null;
        var path = Directory.GetFiles(DirectoryPath, "*.json")
            .OrderByDescending(File.GetCreationTimeUtc)
            .FirstOrDefault();
        return path is null ? null : Import(path);
    }

    private static void Validate(ThemeProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (string.IsNullOrWhiteSpace(profile.Name) || profile.Name.Length > 48)
            throw new InvalidDataException("Profile name must contain 1–48 characters.");
        if (!ColorPattern.IsMatch(profile.AccentHex) ||
            !ColorPattern.IsMatch(profile.BackgroundHex) ||
            !ColorPattern.IsMatch(profile.SurfaceHex))
            throw new InvalidDataException("Profile colors must be #RRGGBB or #AARRGGBB values.");
        if (!double.IsFinite(profile.SurfaceOpacity) || profile.SurfaceOpacity is < 0 or > 1)
            throw new InvalidDataException("Surface opacity must be between 0 and 1.");
        if (profile.PerformanceMode is not ("Lightweight" or "Balanced" or "Maximum visuals"))
            throw new InvalidDataException("Unknown performance mode.");
        if (profile.WindowBackdrop is not ("mica" or "acrylic" or "none"))
            throw new InvalidDataException("Unknown window material.");
    }
}
