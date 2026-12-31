namespace GlassOS.Core.Themes;

public sealed class ThemeProfile
{
    public string Name { get; set; } = "Graphite Glass";
    public string Description { get; set; } = "Dark graphite with cool silver accents.";
    public string AccentHex { get; set; } = "#A9B7C8";
    public string BackgroundHex { get; set; } = "#171B22";
    public string SurfaceHex { get; set; } = "#252B35";
    public double SurfaceOpacity { get; set; } = 0.78;
    public bool PreferDarkMode { get; set; } = true;
    public bool EnableWindowsTransparency { get; set; } = true;
    public bool UseTaskbarAccent { get; set; }
    public bool AlignTaskbarLeft { get; set; }
    public bool ShowWidgets { get; set; } = true;
    public bool ShowTaskView { get; set; } = true;
    public bool ShowFileExtensions { get; set; } = true;
    public bool ShowHiddenFiles { get; set; }
    public bool OpenExplorerToThisPc { get; set; }
    public bool ExplorerCompactView { get; set; }
    public bool ExplorerShowAllFolders { get; set; }
    public string PerformanceMode { get; set; } = "Balanced";
    public string WindowBackdrop { get; set; } = "mica";

    public static ThemeProfile GraphiteGlass() => new();

    public static ThemeProfile SilverMist() => new()
    {
        Name = "Silver Mist",
        Description = "Cool silver accents over a deep neutral base.",
        AccentHex = "#C4CCD6",
        BackgroundHex = "#15191F",
        SurfaceHex = "#29313B",
        SurfaceOpacity = 0.72
    };
}
