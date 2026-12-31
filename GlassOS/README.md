# GlassOS

GlassOS is a Windows 11 customization control center focused on a restrained Liquid Glass aesthetic: graphite surfaces, translucent layers, soft blur, rounded geometry and monochrome iconography.

## Current status — development build

The WPF control center currently includes:
- three local preview palettes: Graphite Glass, Silver Mist and Obsidian;
- a live opacity control for GlassOS preview surfaces;
- reversible Windows dark-mode and transparency settings;
- JSON backups and restore for the settings GlassOS manages;
- links to the official upstream projects selected for optional shell effects;\n- read-only Windows diagnostics: edition, display version, build/UBR, architecture, administrator status and Explorer process state;\n- automatic compatibility warning when the detected OS is not identified as Windows 11;\n- conservative, read-only status assessments for the selected shell integrations, based on their upstream documentation.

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

A GitHub Actions workflow builds the WPF project on Windows for each push and pull request that changes GlassOS.

## Selected upstream components

GlassOS does not redistribute third-party binaries at this stage. Use only the official project pages linked in the app:

- [DWMBlurGlass](https://github.com/Maplespe/DWMBlurGlass) — global title-bar blur/material effects; LGPL-3.0. Upstream warns against unofficial downloads and notes that some blur methods may not work on Insider builds.
- [ExplorerBlurMica](https://github.com/Maplespe/ExplorerBlurMica) — blur/Acrylic/Mica for the actual File Explorer; LGPL-3.0. Its documented installation registers a shell extension and requires administrator rights.
- [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB) — taskbar transparency/Acrylic; GPL-3.0.

These projects have different installation and rollback mechanisms. GlassOS must verify Windows build compatibility, check official release assets and provide a tested uninstall/restore path before automating any of them.

See [the upstream integration review](docs/integrations/UPSTREAM_REVIEW.md) for the compatibility notes and installation risks reviewed on 2026-12-31.\n\n## Safety

- No patching of Windows system binaries.
- No silent DLL injection or third-party binary installation.
- Back up managed settings before applying them.
- Third-party integrations remain manual until their installation and recovery paths are implemented and tested.

## Roadmap

1. Build validation and UI polish.
2. Theme profile import/export and persisted preferences.
3. Per-release compatibility rules for optional shell components, based on the detected Windows build.
4. Optional Explorer and DWM adapters with backup, health check and rollback.
5. Taskbar/Start integration and monochrome icon packs.
