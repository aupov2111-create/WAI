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

InstallPlan.CanExecute is hard-coded to false. There is no installer implementation behind this interface.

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

ExplorerBlurMica is particularly sensitive because its documented setup registers a shell extension DLL and requires elevated rights. It must not be silently installed.
