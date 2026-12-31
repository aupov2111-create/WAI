using Xunit;
using GlassOS.Core.Services;

namespace GlassOS.Core.Tests;

public sealed class ResourceUsageServiceTests
{
    [Fact]
    public void Capture_ReturnsNonNegativeMeasurements()
    {
        var snapshot = new ResourceUsageService().Capture();

        Assert.True(snapshot.WorkingSetBytes > 0);
        Assert.True(snapshot.PrivateBytes > 0);
        Assert.True(snapshot.ManagedHeapBytes >= 0);
    }

    [Fact]
    public void FormatMegabytes_FormatsBytesAsOneDecimalMegabytes()
    {
        Assert.Equal("1.0 MB", ResourceUsageSnapshot.FormatMegabytes(1024L * 1024));
        Assert.Equal("0.5 MB", ResourceUsageSnapshot.FormatMegabytes(512L * 1024));
    }
}
