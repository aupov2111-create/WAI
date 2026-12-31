# Architecture

## Projects

- **GlassOS** — WPF desktop control center and presentation layer.
- **GlassOS.Core** — theme models and Windows settings/backup services.

## Principles

1. Prefer documented Windows APIs and per-user settings.
2. Never overwrite Windows binaries or take ownership of protected system folders.
3. Treat third-party shell extensions as optional adapters, not hard dependencies.
4. Snapshot every managed value before applying a profile.
5. Make unsupported features visibly unavailable rather than pretending they work.

## Integration strategy

The first milestone only manages a small, reversible subset of HKCU personalization settings. DWM blur, Explorer materials, taskbar styling and Start menu styling require separate compatibility adapters. Each adapter must declare supported Windows builds, upstream license, installation method, health check and uninstall/restore procedure before it can be enabled.

## Theme profile

A profile is data, not executable code. Profiles should contain colors, opacity targets, corner preferences and feature flags. Imported profiles must be validated and must never run scripts.
