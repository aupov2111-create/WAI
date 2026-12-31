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
            "Registers a third-party shell extension DLL; an incompatible build may destabilize Explorer.",
            "Use the upstream uninstaller and keep a recovery path to restart Explorer in Safe Mode."),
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
