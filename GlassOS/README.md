# GlassOS

GlassOS is a Windows 11 customization control center focused on a restrained Liquid Glass aesthetic: graphite surfaces, translucent layers, soft blur, rounded geometry and monochrome iconography.

## Current status — development build

The WPF control center currently includes:
- three local preview palettes: Graphite Glass, Silver Mist and Obsidian;
- a live opacity control for GlassOS preview surfaces;
- Lightweight, Balanced and Maximum visuals performance profiles, persisted with theme profiles;
- manual resource snapshot showing GlassOS working set, private memory and managed .NET heap;
- reversible Windows dark-mode and transparency settings;
- JSON backups and restore for the settings GlassOS manages;
- links to the official upstream projects selected for optional shell effects;
- a read-only shell integration catalog with Windows-build/architecture/privilege checks, dry-run plans and a non-bypassable block for ExplorerBlurMica while its upstream crash report remains unresolved;
- a recovery-readiness gate requiring exact registry-footprint knowledge, verified file/registry backups, tested unregistration, tested Explorer recovery and resolution of upstream issues;
- on-demand verification of the official ExplorerBlurMica release, explicit x64 ZIP staging with byte-count/SHA-256 verification, and bounded isolated archive inspection with a per-file hash manifest (no installation or DLL registration);
- read-only Windows diagnostics: edition, display version, build/UBR, architecture, administrator status and Explorer process state;
- automatic compatibility warning when the detected OS is not identified as Windows 11;
- conservative, read-only status assessments for the selected shell integrations, based on their upstream documentation.

**Performance policy:** GlassOS is designed as an on-demand control center, not a resident shell replacement. The current build has no polling loop, tray agent, startup background service or continuous animation loop. Lightweight mode uses opaque preview panels and selects Windows transparency off in the UI; that Windows setting changes only after the user presses Apply to Windows. The resource panel measures the GlassOS process only and samples only on button press; it does not claim whole-system RAM usage. No fixed RAM figures are claimed until a release build is profiled on real Windows hardware. Maximum visuals may increase GPU/compositor work depending on the machine.

**Important:** this is not yet a complete system-wide Liquid Glass installer. The theme and opacity controls currently preview the GlassOS application; the Windows apply button changes only the supported per-user personalization settings. Explorer, taskbar, Start and icon modules are not installed or controlled yet.

## Requirements

- Windows 11
- .NET 8 SDK (Windows Desktop workload)

## Build

Open `src/GlassOS/GlassOS.csproj` in Visual Studio 2022 or run:

```powershell
dotnet build src/GlassOS/GlassOS.csproj
dotnet run --project src/GlassOS/GlassOS.csproj
```

GitHub Actions builds the WPF project and runs the core unit tests on Windows for each push and pull request that changes GlassOS.

## Selected upstream components

GlassOS does not redistribute third-party binaries at this stage. Use only the official project pages linked in the app:

- [DWMBlurGlass](https://github.com/Maplespe/DWMBlurGlass) — global title-bar blur/material effects; LGPL-3.0. Upstream warns against unofficial downloads and notes that some blur methods may not work on Insider builds.
- [ExplorerBlurMica](https://github.com/Maplespe/ExplorerBlurMica) — blur/Acrylic/Mica for the actual File Explorer; LGPL-3.0. Its documented installation registers a shell extension and requires administrator rights.
- [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB) — taskbar transparency/Acrylic; GPL-3.0. GlassOS can verify the official latest release metadata and stage the x64 portable ZIP after checking the published SHA-256. It does not launch the app, enable startup or keep a resident taskbar process running. Upstream describes a few MB of RAM and almost no CPU use; actual usage must be measured on the target machine.

These projects have different installation and rollback mechanisms. GlassOS assesses declared prerequisites and generates a dry-run checklist. ExplorerBlurMica's official ZIP may be staged and inspected, but the integration is currently blocked because upstream issue #295 documents crashes in unrelated NVIDIA software after DLL registration, with a follow-up report after release 2.1.0. No DLL is registered, loaded or installed. See [the integration safety model](docs/integrations/INTEGRATION_SAFETY_MODEL.md) and [the ExplorerBlurMica recovery gate](docs/integrations/EXPLORERBLURMICA_RECOVERY_GATE.md).

See [the upstream integration review](docs/integrations/UPSTREAM_REVIEW.md) for the compatibility notes and installation risks reviewed on 2026-12-31.

## Safety

- No patching of Windows system binaries.
- No silent DLL injection or third-party binary installation.
- Back up managed settings before applying them.
- ExplorerBlurMica is hard-blocked by a known upstream stability report. Staging and ZIP inspection are inspection-only; no DLL is loaded or registered.
- Never run upstream batch scripts that force-terminate Explorer as part of an unverified installation flow.
- TranslucentTB is an optional user-session application, not a built-in Windows effect. Its process remains resident while active; GlassOS only stages a verified package and never launches it or enables startup.
- Third-party integrations remain uninstalled until their installation and recovery paths are implemented and tested.

## Roadmap

1. Build validation and UI polish.
2. Profile release builds on representative Windows 11 hardware; set measurable RAM/CPU budgets before adding resident integrations.
2. Theme profile import/export and persisted preferences.
3. Per-release compatibility rules for optional shell components, based on the detected Windows build.
4. Optional Explorer and DWM adapters with backup, health check and rollback.
5. Taskbar/Start integration and monochrome icon packs.
