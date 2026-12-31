namespace GlassOS.Core.Services;

public sealed class ShellIntegrationAssessmentService
{
    public sealed record Assessment(string Name, string State, string Detail, string UpstreamUrl);

    public IReadOnlyList<Assessment> Assess(WindowsEnvironmentService.EnvironmentSnapshot system)
    {
        if (!system.IsWindows11)
        {
            return new[]
            {
                new Assessment("DWMBlurGlass", "Not evaluated", "This GlassOS build currently targets Windows 11; verify the upstream Windows 10 support separately.", "https://github.com/Maplespe/DWMBlurGlass"),
                new Assessment("ExplorerBlurMica", "Not evaluated", "No automatic installation or compatibility decision is made for this system.", "https://github.com/Maplespe/ExplorerBlurMica"),
                new Assessment("TranslucentTB", "Not evaluated", "No automatic installation or compatibility decision is made for this system.", "https://github.com/TranslucentTB/TranslucentTB")
            };
        }

        var is25H2 = system.DisplayVersion.Equals("25H2", StringComparison.OrdinalIgnoreCase);
        var is24H2 = system.DisplayVersion.Equals("24H2", StringComparison.OrdinalIgnoreCase);
        var is23H2 = system.DisplayVersion.Equals("23H2", StringComparison.OrdinalIgnoreCase);
        var is22H2 = system.DisplayVersion.Equals("22H2", StringComparison.OrdinalIgnoreCase);

        return new[]
        {
            new Assessment(
                "DWMBlurGlass",
                is25H2 ? "Upstream: preliminary support" : "Manual review required",
                is25H2
                    ? "The upstream release notes mention preliminary Windows 11 25H2 compatibility. Do not auto-install; confirm the exact release and backup/restore steps."
                    : "Upstream lists Windows 11 support, but some blur methods may fail on Insider builds. Confirm the current release against this exact build.",
                "https://github.com/Maplespe/DWMBlurGlass/releases"),
            new Assessment(
                "ExplorerBlurMica",
                is23H2 || is22H2 ? "Documented layout profile" : "Manual review required",
                is23H2
                    ? "The upstream README documents a Windows 11 23H2 WinUI 3 profile. Installation registers a shell DLL and requires administrator rights."
                    : is22H2
                        ? "The upstream README documents Windows 11 22H2 XamlIslands profiles. Installation registers a shell DLL and requires administrator rights."
                        : "The README examples cover Windows 11 22H2 and 23H2 layouts. This version needs an explicit compatibility check before use.",
                "https://github.com/Maplespe/ExplorerBlurMica"),
            new Assessment(
                "TranslucentTB",
                "Release check required",
                "The upstream project supports Windows 11 and publishes a 2026.1 release, but GlassOS must verify its current package and taskbar behavior before offering installation.",
                "https://github.com/TranslucentTB/TranslucentTB/releases")
        };
    }
}
