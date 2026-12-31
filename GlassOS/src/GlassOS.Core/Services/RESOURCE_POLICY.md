# GlassOS resource policy

GlassOS is an on-demand WPF control center, not a replacement shell.

## Runtime rules

- No resident Windows service, tray process, startup agent or background polling by default.
- Resource diagnostics run only after the user presses Refresh.
- No periodic timers are used for resource sampling.
- Prefer built-in Windows composition and per-user settings over custom always-on effects.
- Optional third-party shell integrations must be independently measured and removable.
- Avoid full-screen acrylic blur and continuously animated backgrounds in the Lightweight profile.

## Measurements

The in-app snapshot reports the GlassOS process working set, private bytes and managed .NET heap. These are process measurements, not a promise of total system memory use. Values vary with window size, .NET runtime, Windows build and installed integrations.

Do not publish fixed RAM claims until profiling release builds on representative Windows 11 hardware.
