using Microsoft.Win32;

namespace GlassOS.Core.Services;

public sealed class WindowsAppearanceService
{
    private const string PersonalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public sealed record AppearanceSnapshot(int? AppsUseLightTheme, int? SystemUsesLightTheme, int? EnableTransparency);

    public AppearanceSnapshot Capture()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizePath, writable: false);
        return new AppearanceSnapshot(
            ReadDword(key, "AppsUseLightTheme"),
            ReadDword(key, "SystemUsesLightTheme"),
            ReadDword(key, "EnableTransparency"));
    }

    public void Apply(bool darkMode, bool transparency)
    {
        using var key = Registry.CurrentUser.CreateSubKey(PersonalizePath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows personalization settings.");
        key.SetValue("AppsUseLightTheme", darkMode ? 0 : 1, RegistryValueKind.DWord);
        key.SetValue("SystemUsesLightTheme", darkMode ? 0 : 1, RegistryValueKind.DWord);
        key.SetValue("EnableTransparency", transparency ? 1 : 0, RegistryValueKind.DWord);
    }

    public void Restore(AppearanceSnapshot snapshot)
    {
        using var key = Registry.CurrentUser.CreateSubKey(PersonalizePath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows personalization settings.");
        RestoreValue(key, "AppsUseLightTheme", snapshot.AppsUseLightTheme);
        RestoreValue(key, "SystemUsesLightTheme", snapshot.SystemUsesLightTheme);
        RestoreValue(key, "EnableTransparency", snapshot.EnableTransparency);
    }

    private static int? ReadDword(RegistryKey? key, string name)
    {
        var value = key?.GetValue(name);
        return value is int number ? number : null;
    }

    private static void RestoreValue(RegistryKey key, string name, int? value)
    {
        if (value.HasValue) key.SetValue(name, value.Value, RegistryValueKind.DWord);
        else key.DeleteValue(name, throwOnMissingValue: false);
    }
}
