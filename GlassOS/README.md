# GlassOS

GlassOS is a Windows 11 customization control center focused on a restrained Liquid Glass aesthetic: graphite surfaces, translucent layers, soft blur, rounded geometry and monochrome iconography.

## Current status — development build

The WPF control center currently includes:
- native DWM system backdrop control for the GlassOS window: Mica, Desktop Acrylic and None through documented Windows 11 22H2+ APIs, persisted with each theme profile;
- three local preview palettes: Graphite Glass, Silver Mist and Obsidian; validated JSON theme-profile import/export with bounded file size and strict field validation; profile storage tests cover round-trip compatibility and reject malformed colors, invalid opacity and unknown window materials;
- a live opacity control for GlassOS preview surfaces;
- Lightweight, Balanced and Maximum visuals performance profiles, persisted with theme profiles;
- manual resource snapshot showing GlassOS working set, private memory and managed .NET heap;
- reversible Windows dark-mode and transparency settings;
- reversible native taskbar settings: center/left alignment, accent-color tint, Widgets and Task View visibility;
- a native Start-menu control panel that opens the supported Windows 11 Start, taskbar and icon Settings pages without undocumented registry edits or shell replacement;
- a cool-silver monochrome icon preview for the GlassOS interface (no system icon resources or file associations are modified);
- real File Explorer preferences: show file extensions, show hidden files (protected OS files stay hidden), choose This PC or Home as the Explorer launch location, enable compact row spacing and show all folders in the navigation pane; quick links to native Folder Options and Windows color settings;
- JSON backups and restore for all settings GlassOS manages, including taskbar and File Explorer values;
- links to the official upstream projects selected for optional shell effects;
- a read-only shell integration catalog with Windows-build/architecture/privilege checks, dry-run plans and a non-bypassable block for ExplorerBlurMica while its upstream crash report remains unresolved;
- a recovery-readiness gate requiring exact registry-footprint knowledge, verified file/registry backups, tested unregistration, tested Explorer recovery and resolution of upstream issues;
- on-demand verification of the official ExplorerBlurMica release, explicit x64 ZIP staging with byte-count/SHA-256 verification, and bounded isolated archive inspection with a per-file hash manifest (no installation or DLL registration);
- read-only Windows diagnostics: edition, display version, build/UBR, architecture, administrator status and Explorer process state;
- automatic compatibility warning when the detected OS is not identified as Windows 11;
- conservative, read-only status assessments for the selected shell integrations, based on their upstream documentation.

**Performance policy:** GlassOS is designed as an on-demand control center, not a resident shell replacement. The current build has no polling loop, tray agent, startup background service or continuous animation loop. Lightweight mode uses opaque preview panels and selects Windows transparency off in the UI; that Windows setting changes only after the user presses Apply to Windows. The resource panel measures the GlassOS process only and samples only on button press; it does not claim whole-system RAM usage. No fixed RAM figures are claimed until a release build is profiled on real Windows hardware. Maximum visuals may increase GPU/compositor work depending on the machine.

**Important:** this is not yet a complete system-wide Liquid Glass installer. The theme and opacity controls preview the GlassOS application. Its own window can request native Mica or Desktop Acrylic from the documented DWM system-backdrop API on Windows 11 22H2+; the choice is stored in the theme profile, and Windows decides whether to render or fall back. The window remains transparent only when a DWM material is selected; None or an unavailable/rejected DWM API restores an opaque graphite fallback. Older profile JSON without the WindowBackdrop property defaults to Mica. This does not style other application windows, File Explorer or the Start menu. Windows apply changes supported per-user personalization and taskbar settings. Taskbar controls do not create a third-party blur effect: full Acrylic/blur on the system taskbar still requires an optional external component such as TranslucentTB. Explorer's native preferences are controlled, and GlassOS provides direct links to native Folder Options and Windows color settings. Windows 11 supplies Mica to supported Explorer surfaces itself; GlassOS does not force a custom Explorer material or inject code. The Start-menu panel currently opens native Windows Settings rather than writing undocumented Start-menu values. The monochrome icon set is currently an in-app preview only; system-wide icon replacement is not implemented.

## Requirements

- Windows 11
- Windows x64
- .NET 8 SDK for building from source; the CI pipeline also produces a self-contained portable x64 ZIP, so end users do not need to install the .NET runtime separately.

## Build

Open `src/GlassOS/GlassOS.csproj` in Visual Studio 2022 or run:

```powershell
dotnet build src/GlassOS/GlassOS.csproj
dotnet run --project src/GlassOS/GlassOS.csproj
```

GitHub Actions builds the WPF project, runs core unit tests, publishes a self-contained Windows x64 build and uploads `GlassOS-win-x64.zip` as a 30-day workflow artifact for each push and pull request that changes GlassOS.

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

1. Profile the published build on representative Windows 11 hardware and set measurable RAM/CPU budgets.
2. Persist remaining UI preferences and expand profile management only where it remains backward-compatible.
3. Finish the optional TranslucentTB lifecycle only after package inspection, user consent and verified uninstall/recovery behavior.
4. Evaluate Explorer and DWM adapters only after their known issues and rollback requirements are resolved.
5. Add Start-menu and monochrome icon modules with documented Windows-build compatibility.
