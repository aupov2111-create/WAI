# Upstream integration review

Reviewed: 2026-12-31

This document records upstream information for research only. It is not a guarantee that a binary is safe or compatible with a particular PC. GlassOS does not download, install, register, inject or execute these components.

## DWMBlurGlass

- Official repository: https://github.com/Maplespe/DWMBlurGlass
- Purpose: global DWM/title-bar materials including Blur, Acrylic and Mica.
- Upstream compatibility statement: Windows 10 2004 through current Windows 11; some blur methods may not work on Insider builds.
- The latest release notes inspected during this review mention preliminary Windows 11 25H2 compatibility.
- Upstream warns users not to download builds from unofficial sources because malicious repackaging has been observed.
- Before any automation: verify release signature/hash where available, review the exact release notes, preserve upstream uninstall instructions, and test recovery in a disposable Windows environment.

## ExplorerBlurMica

- Official repository: https://github.com/Maplespe/ExplorerBlurMica
- Purpose: Blur/Acrylic/Mica in the actual Windows File Explorer.
- The README includes Windows 11 22H2 XamlIslands and 23H2 WinUI 3 configuration profiles. It does not establish that every later Windows 11 build uses the same internal layout.
- Installation instructions register a shell DLL with administrator rights; uninstall uses the upstream uninstall script / DLL unregistration.
- The README warns that Explorer may crash in some cases and documents an ESC-key recovery route.
- Before any automation: detect the Explorer UI stack, verify the release against the exact Windows build, keep the DLL and configuration in a dedicated directory, and test unregistration and Explorer recovery.

## TranslucentTB

- Official repository: https://github.com/TranslucentTB/TranslucentTB
- Purpose: taskbar transparency, Blur and Acrylic states.
- The upstream README describes Windows 10 and Windows 11 support. The inspected releases page includes release 2026.1 and fixes related to Windows 11 build 26300.10075 / Insider builds.
- The Windows 11 portable package is distributed through the official GitHub releases page; the project also offers Microsoft Store installation.
- Before any automation: verify the current official package, architecture, signing and update channel; do not assume every taskbar mode is available on every Windows build.

## Licensing and redistribution

The upstream projects have separate repositories, dependencies and licensing terms. DWMBlurGlass and ExplorerBlurMica identify LGPLv3 licensing in their READMEs and repositories; repository license listings can include additional GPL-licensed components. TranslucentTB has its own GPL licensing. GlassOS must perform a file-by-file license and notice review before bundling, modifying or redistributing any source or binary.

Until that review is complete, GlassOS only links to official upstream pages and does not redistribute their binaries.

## GlassOS policy

1. A compatibility label is informational, never an install authorization.
2. Never fetch binaries from mirrors, third-party download sites or unofficial chat channels.
3. Do not silently register shell DLLs or inject code into Explorer/DWM.
4. Any future installer must show the exact package source, version, architecture, license, required privileges and rollback procedure before user approval.
5. A component must pass a health check and an uninstall/restore test on the target Windows build before GlassOS can mark it as managed.
