using Xunit;
using GlassOS.Core.Themes;

namespace GlassOS.Core.Tests;

public sealed class ThemeProfileTests
{
    [Fact]
    public void GraphiteGlass_UsesBalancedDefaults()
    {
        var profile = ThemeProfile.GraphiteGlass();

        Assert.Equal("Graphite Glass", profile.Name);
        Assert.Equal("Balanced", profile.PerformanceMode);
        Assert.InRange(profile.SurfaceOpacity, 0d, 1d);
        Assert.True(profile.ShowWidgets);
        Assert.True(profile.ShowTaskView);
        Assert.False(profile.AlignTaskbarLeft);
        Assert.False(profile.UseTaskbarAccent);
        Assert.True(profile.ShowFileExtensions);
        Assert.False(profile.ShowHiddenFiles);
        Assert.False(profile.OpenExplorerToThisPc);
        Assert.False(profile.ExplorerCompactView);
        Assert.False(profile.ExplorerShowAllFolders);
        Assert.Equal("mica", profile.WindowBackdrop);
    }

    [Fact]
    public void SilverMist_UsesCoolSilverPalette()
    {
        var profile = ThemeProfile.SilverMist();

        Assert.Equal("Silver Mist", profile.Name);
        Assert.Equal("#C4CCD6", profile.AccentHex);
        Assert.InRange(profile.SurfaceOpacity, 0d, 1d);
    }

    [Fact]
    public void TaskbarPreferences_AreStoredInThemeProfile()
    {
        var profile = new ThemeProfile
        {
            UseTaskbarAccent = true,
            AlignTaskbarLeft = true,
            ShowWidgets = false,
            ShowTaskView = false,
            ShowFileExtensions = false,
            ShowHiddenFiles = true,
            OpenExplorerToThisPc = true,
            ExplorerCompactView = true,
            ExplorerShowAllFolders = true,
            WindowBackdrop = "acrylic"
        };

        Assert.True(profile.UseTaskbarAccent);
        Assert.True(profile.AlignTaskbarLeft);
        Assert.False(profile.ShowWidgets);
        Assert.False(profile.ShowTaskView);
        Assert.False(profile.ShowFileExtensions);
        Assert.True(profile.ShowHiddenFiles);
        Assert.True(profile.OpenExplorerToThisPc);
        Assert.True(profile.ExplorerCompactView);
        Assert.True(profile.ExplorerShowAllFolders);
        Assert.Equal("acrylic", profile.WindowBackdrop);
    }

    [Fact]
    public void ProfileStore_ExportsAndImportsRoundTrip()
    {
        var store = new GlassOS.Core.Services.ThemeProfileStore();
        var path = Path.Combine(Path.GetTempPath(), $"glassos-profile-{Guid.NewGuid():N}.json");
        var original = new ThemeProfile
        {
            Name = "Portable Test",
            SurfaceOpacity = 0.64,
            ExplorerCompactView = true,
            ExplorerShowAllFolders = true,
            WindowBackdrop = "acrylic"
        };

        try
        {
            store.Export(original, path);
            var imported = store.Import(path);

            Assert.Equal(original.Name, imported.Name);
            Assert.Equal(original.SurfaceOpacity, imported.SurfaceOpacity);
            Assert.True(imported.ExplorerCompactView);
            Assert.True(imported.ExplorerShowAllFolders);
            Assert.Equal("acrylic", imported.WindowBackdrop);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
