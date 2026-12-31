# Shell integration safety model

GlassOS currently models optional shell integrations without installing or starting them.

## Supported metadata catalog

The initial catalog tracks ExplorerBlurMica, DWMBlurGlass and TranslucentTB. Each entry records its upstream repository, license, declared minimum Windows build, architecture allow-list, privilege requirements and recovery notes.

These values are conservative screening metadata, not a vendor compatibility guarantee. The upstream project and its current release notes remain authoritative.

## Compatibility assessment

The assessment checks Windows 11 identification, minimum and optional maximum Windows build, process architecture, and administrator requirement.

A positive result means only that the local prerequisites match the catalog. It does not verify a specific release binary, signature, checksum, runtime behavior or Insider compatibility.

## Dry-run only

InstallPlanFactory creates a human-readable checklist. It does not download files, change registry keys, register DLLs, inject into processes, create services, or restart Explorer.

InstallPlan.CanExecute is hard-coded to false. There is no installer implementation behind this interface. Known upstream blockers are enforced again inside InstallPlanFactory, so passing a manually constructed positive compatibility result cannot bypass them.

## Requirements before any real installer

A future installer must separately implement and test:
1. official-release provenance and release-asset selection;
2. cryptographic hash verification and signature verification where provided;
3. architecture and Windows-build matching against the exact release;
4. license and redistribution review;
5. pre-install backup with restore verification;
6. explicit user confirmation before privileged actions;
7. bounded health checks and a tested uninstall/recovery path;
8. no resident polling or startup agent unless the user explicitly opts in and the resource cost is measured.

ExplorerBlurMica is particularly sensitive because its documented setup registers a shell extension DLL and requires elevated rights. Its catalog entry is hard-blocked while upstream issue #295 remains unresolved. The upstream 2.1.0 release notes do not state that this host-process crash is fixed, and a later issue comment reports the same error after that release. See [the recovery gate](EXPLORERBLURMICA_RECOVERY_GATE.md).

## ExplorerBlurMica release metadata check

The control center can query the official GitHub latest-release API on demand. The check requires the publisher account to be Maplespe, a non-draft/non-prerelease release, the exact x64 archive name, a positive asset size, a 64-character SHA-256 digest published by GitHub, and an HTTPS download URL under the official repository release path.

This validates release metadata and provenance signals only. It does not download the archive, calculate a local file hash, verify a code signature, inspect archive contents, or install/register the DLL. The request runs only after the user presses the check button; there is no polling or background network activity.

After a successful metadata check, the user may explicitly choose to stage the x64 ZIP. The downloader accepts only the official HTTPS GitHub release path, caps the archive at 25 MiB, checks the exact published byte count, computes SHA-256 locally, compares it with the release digest, and only then moves the archive into the per-user LocalAppData GlassOS/Staging directory. Failed or partial downloads are deleted. A separate user action rechecks the digest and extracts safe regular files into an isolated per-release subdirectory. Known executable/script/registry/shortcut payloads are streamed for hashing and listed as skipped; they are not extracted or launched. This still does not establish that the DLL is safe to load; code-signature/provenance review and an explicit installation/rollback workflow remain separate gates.


## ZIP inspection and isolated extraction

After staging, GlassOS can re-hash the ZIP against the previously verified release digest and extract it into `%LocalAppData%\\GlassOS\\Staging\\ExplorerBlurMica\\<tag>` for inspection only. Extraction rejects absolute paths, parent traversal, duplicate paths (case-insensitive), symbolic links/reparse points, executable installers and scripts. It is bounded to 64 ZIP entries, 10 MiB per file and 20 MiB total expanded file content. Every extracted regular file is listed with its relative path, byte count and SHA-256. A failed extraction removes its output directory. No EXE or script is launched; no DLL is loaded, registered or installed.

The upstream 2.1.0 release notes state that full source releases stopped after 2.0.0. GlassOS therefore treats the published x64 archive as a binary release and does not claim that the current release binary can be audited from the public source tree. The ZIP inspection unit tests use synthetic archives; the actual upstream ZIP has not yet been downloaded and validated end-to-end in CI.
