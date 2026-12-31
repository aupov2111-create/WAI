namespace GlassOS.Core.Integrations;

public static class IntegrationCatalog
{
    private static readonly IReadOnlySet<HostArchitecture> X64Only =
        new HashSet<HostArchitecture> { HostArchitecture.X64 };

    public static IReadOnlyList<IntegrationDescriptor> All { get; } =
    [
        new(
            IntegrationId.ExplorerBlurMica,
            "ExplorerBlurMica",
            "https://github.com/Maplespe/ExplorerBlurMica",
            "LGPL-3.0",
            22621,
            null,
            X64Only,
            true,
            true,
            "Registers an opaque third-party shell extension DLL. A confirmed open upstream report documents crashes in unrelated software after registration.",
            "Do not install while the upstream host-process crash report remains unresolved. Upstream uninstall scripts force-terminate Explorer; GlassOS must not run them.",
            true,
            "Blocked: upstream issue #295 remains open. A follow-up comment dated 2026-11-07 reports the same NVIDIA installer crash after the 2.1.0 release. The 2.1.0 release notes do not claim this issue is fixed."),
        new(
            IntegrationId.DwmBlurGlass,
            "DWMBlurGlass",
            "https://github.com/Maplespe/DWMBlurGlass",
            "LGPL-3.0",
            19041,
            null,
            X64Only,
            true,
            true,
            "Changes desktop window-manager rendering behavior; some methods may fail on Insider builds.",
            "Disable or uninstall using the official upstream package before further troubleshooting."),
        new(
            IntegrationId.TranslucentTb,
            "TranslucentTB",
            "https://github.com/TranslucentTB/TranslucentTB",
            "GPL-3.0",
            19041,
            null,
            X64Only,
            false,
            false,
            "User-session taskbar customization; behavior can vary between Windows releases.",
            "Exit the app or uninstall it through its official distribution channel.")
    ];

    public static IntegrationDescriptor? Find(IntegrationId id) =>
        All.FirstOrDefault(item => item.Id == id);
}
