# ExplorerBlurMica installation and recovery gate

**Current decision: BLOCKED — inspection only.**

## Why GlassOS blocks it

The latest official release endpoint currently identifies ExplorerBlurMica 2.1.0, published 2026-10-12. Its notes describe stability/performance changes but do not explicitly state that the reported host-process crash is fixed.

Upstream issue #295 was opened 2026-10-05. It documents ExplorerBlurMica being loaded into NVIDIA's installer and causing an unhandled C++ exception; the reporter says unregistering the extension and restarting Explorer allowed the same installer to complete. A follow-up comment dated 2026-11-07 reports the same error after release 2.1.0. The issue remained open on 2026-12-31.

This is a user-reported upstream issue, not a formal vendor security advisory. GlassOS nevertheless treats it as a hard installation blocker because the failure affects unrelated software and the release binary is not fully auditable from the public source tree.

## Upstream script behavior

The public src/register.cmd and src/uninstall.cmd scripts:
- request administrator elevation;
- call regsvr32 to register/unregister ExplorerBlurMica.dll;
- then force-terminate explorer.exe with taskkill /F and start it again.

They do not expose a structured transaction result to GlassOS. They restart Explorer even if the regsvr32 command reports a problem. GlassOS must not run these scripts or imitate their unconditional force-restart behavior.

## Why a generic registry export is not an acceptable backup

The 2.1.0 release is distributed as a binary archive; upstream states that full source releases stopped after 2.0.0. The exact COM class IDs, registry keys and values touched by the current DLL cannot be established from the available public source. Exporting and later restoring the entire HKCR\CLSID tree would be overly broad and could overwrite unrelated software registrations.

A safe rollback therefore cannot be claimed until the exact registration footprint is known and a narrowly scoped restore has been tested. Do not delete guessed CLSID keys or restore a broad registry hive.

## Required evidence before the block can be reconsidered

The IntegrationRecoveryGate requires all six checks:
1. Exact registry footprint known for the exact release binary.
2. Dedicated installation directory backed up and restored with hashes verified.
3. Narrowly scoped registry backup restored successfully in a disposable Windows environment.
4. DLL unregistration tested on the target Windows build.
5. Explorer recovery tested after both successful and failed registration, without relying on an unconditional force-kill script.
6. The known upstream issue resolved or otherwise conclusively shown not to affect the candidate release.

A missing item keeps the gate closed. The gate is a pure policy check; it does not change Windows, edit the registry, register a DLL or restart Explorer.

## Current GlassOS behavior

- Release metadata may be checked on demand.
- The official ZIP may be downloaded only after the user explicitly chooses it and the published size/SHA-256 are verified.
- Archive inspection rechecks the hash, rejects unsafe paths/links and enforces size/count limits.
- Executables, scripts, registry-import files and shortcuts are hashed and listed as skipped; they are not extracted or launched.
- The DLL remains an inert file. No COM registration or Explorer restart is performed.
- IntegrationCompatibilityService reports the known upstream issue as a blocker.
- InstallPlanFactory independently enforces the block, so a manually supplied positive compatibility result cannot bypass it.
- InstallPlan.CanExecute remains false.

The synthetic ZIP tests validate the archive-inspection logic. They do not prove that the real upstream ZIP has been inspected end-to-end.