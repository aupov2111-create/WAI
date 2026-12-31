using System.Diagnostics;
using System.Security.Principal;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GlassOS.Core.Services;

public sealed class WindowsEnvironmentService
{
    private const string CurrentVersionPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public sealed record EnvironmentSnapshot(
        string ProductName,
        string DisplayVersion,
        string Build,
        string Architecture,
        bool IsAdministrator,
        bool IsExplorerRunning,
        bool IsWindows11,
        string SupportNote);

    public EnvironmentSnapshot Detect()
    {
        using var key = Registry.LocalMachine.OpenSubKey(CurrentVersionPath, writable: false);
        var product = key?.GetValue("ProductName")?.ToString() ?? "Windows";
        var display = key?.GetValue("DisplayVersion")?.ToString()
            ?? key?.GetValue("ReleaseId")?.ToString() ?? "Unknown";
        var build = key?.GetValue("CurrentBuildNumber")?.ToString() ?? Environment.OSVersion.Version.Build.ToString();
        var ubr = key?.GetValue("UBR") is int revision ? $".{revision}" : string.Empty;
        var fullBuild = $"{build}{ubr}";
        var buildNumber = int.TryParse(build, out var parsed) ? parsed : Environment.OSVersion.Version.Build;
        var isWindows11 = product.Contains("Windows 11", StringComparison.OrdinalIgnoreCase) || buildNumber >= 22000;
        var isAdmin = OperatingSystem.IsWindows() &&
            new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        return new EnvironmentSnapshot(
            product,
            display,
            fullBuild,
            RuntimeInformation.OSArchitecture switch
            {
                Architecture.X64 => "x64",
                Architecture.Arm64 => "arm64",
                Architecture.X86 => "x86",
                _ => "unknown"
            },
            isAdmin,
            Process.GetProcessesByName("explorer").Length > 0,
            isWindows11,
            isWindows11
                ? "Windows 11 detected. Third-party shell modules still require per-release compatibility checks."
                : "This build is not identified as Windows 11. Shell integrations remain disabled.");
    }
}
