using System.Diagnostics;

namespace GlassOS.Core.Services;

public sealed class ResourceUsageService
{
    public ResourceUsageSnapshot Capture()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();

        return new ResourceUsageSnapshot(
            WorkingSetBytes: process.WorkingSet64,
            PrivateBytes: process.PrivateMemorySize64,
            ManagedHeapBytes: GC.GetTotalMemory(forceFullCollection: false));
    }
}

public sealed record ResourceUsageSnapshot(
    long WorkingSetBytes,
    long PrivateBytes,
    long ManagedHeapBytes)
{
    public static string FormatMegabytes(long bytes) =>
        $"{bytes / 1024d / 1024d:0.0} MB";
}
