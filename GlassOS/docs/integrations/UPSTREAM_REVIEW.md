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
- Upstream issue #295 (opened 2026-10-05) documents ExplorerBlurMica.dll being loaded into NVIDIA's installer and causing an unhandled C++ exception; unregistering the DLL and restarting Explorer reportedly restored installer operation. A follow-up comment on 2026-11-07 reports the same error after the 2.1.0 release (published 2026-10-12). The issue remained open when checked on 2026-12-31.
- Release 2.1.0 notes performance and stability refactoring but do not explicitly identify this host-process crash as fixed.
- The upstream register.cmd and uninstall.cmd scripts both invoke regsvr32 and then forcibly terminate and restart explorer.exe; they do not provide GlassOS with a structured transaction or verified rollback result. GlassOS must not execute these scripts.
- Full source releases stopped after 2.0.0, so the 2.1.0 binary's registration footprint and host filtering cannot be audited from the public source tree.
- **GlassOS status: blocked.** A positive Windows build/architecture match does not override this upstream risk. The archive can only be staged and inspected; it cannot be registered or loaded.
- Before reconsideration: upstream must resolve the issue; the exact COM/registry footprint must be established; file and narrowly scoped registry backups must be verified; unregistration and Explorer recovery must be tested on the target build; and the actual release archive must pass inspection.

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
