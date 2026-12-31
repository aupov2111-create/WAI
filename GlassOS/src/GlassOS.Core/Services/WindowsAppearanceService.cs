using Microsoft.Win32;

namespace GlassOS.Core.Services;

public sealed class WindowsAppearanceService
{
    private const string PersonalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string ExplorerAdvancedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    public sealed record AppearanceSnapshot(
        int? AppsUseLightTheme,
        int? SystemUsesLightTheme,
        int? EnableTransparency,
        int? ColorPrevalence = null,
        int? TaskbarAl = null,
        int? TaskbarDa = null,
        int? ShowTaskViewButton = null,
        int? HideFileExt = null,
        int? HiddenFiles = null,
        int? LaunchTo = null,
        int? UseCompactMode = null,
        int? NavPaneShowAllFolders = null);

    public AppearanceSnapshot Capture()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizePath, writable: false);
        using var advanced = OpenAdvancedReadOnly();
        return new AppearanceSnapshot(
            ReadDword(key, "AppsUseLightTheme"),
            ReadDword(key, "SystemUsesLightTheme"),
            ReadDword(key, "EnableTransparency"),
            ReadDword(key, "ColorPrevalence"),
            ReadDword(advanced, "TaskbarAl"),
            ReadDword(advanced, "TaskbarDa"),
            ReadDword(advanced, "ShowTaskViewButton"),
            ReadDword(advanced, "HideFileExt"),
            ReadDword(advanced, "Hidden"),
            ReadDword(advanced, "LaunchTo"),
            ReadDword(advanced, "UseCompactMode"),
            ReadDword(advanced, "NavPaneShowAllFolders"));
    }

    public void Apply(bool darkMode, bool transparency, bool taskbarAccent, bool alignTaskbarLeft, bool showWidgets, bool showTaskView, bool showFileExtensions, bool showHiddenFiles, bool openToThisPc, bool useCompactView, bool showAllFolders)
    {
        using var key = Registry.CurrentUser.CreateSubKey(PersonalizePath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows personalization settings.");
        key.SetValue("AppsUseLightTheme", darkMode ? 0 : 1, RegistryValueKind.DWord);
        key.SetValue("SystemUsesLightTheme", darkMode ? 0 : 1, RegistryValueKind.DWord);
        key.SetValue("EnableTransparency", transparency ? 1 : 0, RegistryValueKind.DWord);
        key.SetValue("ColorPrevalence", taskbarAccent ? 1 : 0, RegistryValueKind.DWord);

        using var advanced = Registry.CurrentUser.CreateSubKey(ExplorerAdvancedPath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows taskbar settings.");
        advanced.SetValue("TaskbarAl", alignTaskbarLeft ? 0 : 1, RegistryValueKind.DWord);
        advanced.SetValue("TaskbarDa", showWidgets ? 1 : 0, RegistryValueKind.DWord);
        advanced.SetValue("ShowTaskViewButton", showTaskView ? 1 : 0, RegistryValueKind.DWord);
        advanced.SetValue("HideFileExt", showFileExtensions ? 0 : 1, RegistryValueKind.DWord);
        advanced.SetValue("Hidden", showHiddenFiles ? 1 : 2, RegistryValueKind.DWord);
        advanced.SetValue("LaunchTo", openToThisPc ? 1 : 2, RegistryValueKind.DWord);
        advanced.SetValue("UseCompactMode", useCompactView ? 1 : 0, RegistryValueKind.DWord);
        advanced.SetValue("NavPaneShowAllFolders", showAllFolders ? 1 : 0, RegistryValueKind.DWord);
    }

    public void Restore(AppearanceSnapshot snapshot)
    {
        using var key = Registry.CurrentUser.CreateSubKey(PersonalizePath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows personalization settings.");
        RestoreValue(key, "AppsUseLightTheme", snapshot.AppsUseLightTheme);
        RestoreValue(key, "SystemUsesLightTheme", snapshot.SystemUsesLightTheme);
        RestoreValue(key, "EnableTransparency", snapshot.EnableTransparency);
        RestoreValue(key, "ColorPrevalence", snapshot.ColorPrevalence);
        using var advanced = Registry.CurrentUser.CreateSubKey(ExplorerAdvancedPath, writable: true)
            ?? throw new InvalidOperationException("Could not open Windows taskbar settings.");
        RestoreValue(advanced, "TaskbarAl", snapshot.TaskbarAl);
        RestoreValue(advanced, "TaskbarDa", snapshot.TaskbarDa);
        RestoreValue(advanced, "ShowTaskViewButton", snapshot.ShowTaskViewButton);
        RestoreValue(advanced, "HideFileExt", snapshot.HideFileExt);
        RestoreValue(advanced, "Hidden", snapshot.HiddenFiles);
        RestoreValue(advanced, "LaunchTo", snapshot.LaunchTo);
        RestoreValue(advanced, "UseCompactMode", snapshot.UseCompactMode);
        RestoreValue(advanced, "NavPaneShowAllFolders", snapshot.NavPaneShowAllFolders);
    }

    private static RegistryKey? OpenAdvancedReadOnly() => Registry.CurrentUser.OpenSubKey(ExplorerAdvancedPath, writable: false);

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
