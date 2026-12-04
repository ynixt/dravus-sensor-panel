# Proposal

## Why

LibreHardwareMonitorLib 0.9.6 brings updated hardware support and requires PawnIO for Windows sensors that need direct hardware access. The 0.1.0 release also moves Dravus Sensor Panel to .NET 11 so it can use current Avalonia, ReactiveUI, and WASAPI releases and address NuGet security advisories.

## Changes

- Upgrade LibreHardwareMonitorLib from 0.9.4 to 0.9.6.
- Read timing sensors in nanoseconds through the existing hardware collector.
- Version the panel SDK and offer to migrate legacy sensor bindings on startup and after import. Recover any sensor type when the available sensor can be identified.
- Save and reopen the panel when migration is accepted. A manual or automatic save advances the SDK version even if migration was declined.
- **BREAKING** Windows users need PawnIO for sensors that depend on driver-level access. Add installation steps to the README.
- **BREAKING** Target .NET 11 for version 0.1.0. The portable build requires the .NET 11 runtime, which the self-contained Windows x64 build bundles.
- Upgrade the UI, charting, audio, serialization, dependency injection, units, and task scheduling packages. Adapt the editor, window decorations, reactive bindings, YAML inspector, and volume sensor to their updated APIs.
- Adopt the MIT-licensed TreeDataGrid fork and replace ImageSharp with Magick.NET to address security advisories without adding a build-time license key.
- Update both GitHub Actions builds and document the new runtime requirement. Set the Windows assembly identity to 0.1.0.0.

## Capabilities

### New Capabilities

- `hardware-sensor-monitoring`: Hardware sensor readings, Windows driver setup, and migration of sensor bindings in versioned panels.

### Modified Capabilities

None.

## Impact

The change affects the NuGet package graph, hardware and volume collectors, panel editor and charting UI, image import, YAML serialization, Windows manifest, GitHub Actions builds, and README setup instructions.
