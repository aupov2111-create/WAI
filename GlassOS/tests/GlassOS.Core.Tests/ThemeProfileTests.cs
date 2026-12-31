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
    }

    [Fact]
    public void SilverMist_UsesCoolSilverPalette()
    {
        var profile = ThemeProfile.SilverMist();

        Assert.Equal("Silver Mist", profile.Name);
        Assert.Equal("#C4CCD6", profile.AccentHex);
        Assert.InRange(profile.SurfaceOpacity, 0d, 1d);
    }
}
