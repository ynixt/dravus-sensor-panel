# Tasks

## 1. Hardware monitoring

- [x] 1.1 Upgrade LibreHardwareMonitorLib to 0.9.6 and verify NuGet resolves that version.
- [x] 1.2 Map timing readings to the nanosecond unit and verify the collector compiles.

## 2. Windows setup

- [x] 2.1 Add the PawnIO requirement and installation steps to the README and verify them against the official download page.

## 3. Integration verification

- [x] 3.1 On Windows with PawnIO installed, open Dravus Sensor Panel and verify sensor readings appear. Check timing readings if the hardware exposes them.

## 4. Runtime and dependency updates

- [x] 4.1 Target .NET 11, update both GitHub Actions builds, and document the portable runtime requirement.
- [x] 4.2 Upgrade to Avalonia 12, adopt the MIT-licensed TreeDataGrid fork, and adapt the editor bindings, window decorations, and sensor picker bindings.
- [x] 4.3 Migrate to the System.Reactive edition of ReactiveUI.Avalonia, register it at startup, and reference DynamicData directly.
- [x] 4.4 Upgrade WASAPI and adapt the Windows volume collector to handle an unavailable default output device.
- [x] 4.5 Update LiveCharts, Markdown, MessageBox, dependency injection, TaskScheduler, UnitsNet, and YamlDotNet. Adapt the YAML inspector to the new parsing API.
- [x] 4.6 Replace ImageSharp with Magick.NET and verify the supported image formats, EXIF orientation, transparency, and 16-bit PNG import.

## 5. Release verification

- [x] 5.1 Set the project version to 0.1.0 and the Windows assembly identity to 0.1.0.0. Verify the compiled assembly version.
- [x] 5.2 Build and publish the portable and self-contained Windows x64 distributions with the .NET 11 SDK. Audit direct and transitive NuGet dependencies for both configurations.
- [x] 5.3 Exercise editor group expansion, reactive UI updates, chart rendering, the panel finder, the chart form, existing YAML load and save, and Windows volume readings.

## 6. Versioned panel migration

- [x] 6.1 Register the SDK 2 migration in a numbered file. Verify recovery of legacy fan, temperature, and voltage bindings with simulated sensors, including nested items, exact matches, and ambiguous references.
- [x] 6.2 Version panel saves and share the confirmation flow between opening and importing. Verify implicit SDK 1, acceptance with save and reload, repeated offers after decline, and the SDK bump after an ordinary save.
