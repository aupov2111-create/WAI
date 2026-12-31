# GlassOS

GlassOS is a Windows 11 customization control center focused on a restrained Liquid Glass aesthetic: graphite surfaces, translucent layers, soft blur, rounded geometry and monochrome iconography.

## Current status

This is the initial application foundation, not a finished system-wide skin. The app currently provides:
- a WPF control-center shell;
- a small set of appearance controls backed by documented per-user Windows settings;
- JSON theme profiles;
- export and restore of the settings GlassOS manages.

Explorer, taskbar, Start menu and system-wide DWM effects are deliberately shown as planned integrations until their compatibility and rollback behavior are verified on the target Windows build.

## Requirements

- Windows 11
- .NET 8 SDK (Windows Desktop workload)

## Build

Open `src/GlassOS/GlassOS.csproj` in Visual Studio 2022 (17.8+) or run:

```powershell
dotnet build src/GlassOS/GlassOS.csproj
dotnet run --project src/GlassOS/GlassOS.csproj
```

## Safety

GlassOS does not patch Windows system files. Before changing managed settings, create a backup from the app. Restore returns the managed registry values to the exported snapshot. Some Windows shell changes may require signing out or restarting Explorer.

## Roadmap

1. Validate the settings engine on current Windows 11 builds.
2. Add theme import/export and preview.
3. Integrate optional open-source DWM/Explorer effects only after checking upstream license, release status and OS compatibility.
4. Add taskbar and Start integrations with a one-click rollback path.
5. Add monochrome icon packs and per-component enable/disable controls.
