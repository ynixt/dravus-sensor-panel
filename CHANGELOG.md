# Changelog

Notable changes to Dravus Sensor Panel are documented here in reverse chronological order.

## 0.1.0 (Upcoming)

### Breaking Changes

- **.NET 11 runtime.** The portable build now requires .NET 11. Install the runtime before upgrading. The self-contained Windows x64 build includes the runtime. [.NET 11 downloads](https://dotnet.microsoft.com/download/dotnet/11.0)
- **PawnIO on Windows.** Install the signed PawnIO driver to read sensors that need direct hardware access. Libre Hardware Monitor switched from WinRing0 to PawnIO in version 0.9.5. [Windows setup](README.md#windows-setup)
- **Panels with groups.** Panels that use the new grouping feature require Dravus Sensor Panel 0.1.0 or later to open.

### Added

- Group and ungroup panel items, including nested groups, from the panel editor.
- Version panel files with `sdk_version`. When opening or importing an older panel, Dravus offers to migrate sensor bindings. Accepting saves and reloads the migrated panel. Declining leaves unresolved readings blank and the prompt returns on the next launch until the panel is saved manually or automatically.
- Display supported hardware timing sensors in nanoseconds.

### Changed

- Upgraded Libre Hardware Monitor from 0.9.4 to 0.9.6.
- Updated Avalonia, ReactiveUI, LiveCharts, and other dependencies. Switched the panel editor to a hierarchical item tree.
- Updated image imports to use Magick.NET, with support for PNG transparency and 16-bit image data.

### Fixed

- Recover legacy sensor bindings when the saved reference or item description identifies a compatible reading. This includes fan percentages and other sensor types whose identifiers changed. Ambiguous references are preserved for manual resolution.
- Keep Windows volume monitoring working when no default audio output device is available by skipping the reading until a device is available.

## [0.0.5]

### Fixed

- Restored missing sensor readings by rolling back Libre Hardware Monitor to 0.9.4.

## [0.0.4]

### Fixed

- Fixed editing existing panel items.

## [0.0.3]

### Added

- Added item transparency, text case options, and regular expression replacements for panel text.

### Changed

- Upgraded Libre Hardware Monitor to 0.9.6.

### Fixed

- Fixed panel window movement.

## [0.0.2]

### Added

- Added an option to start Dravus Sensor Panel automatically with Windows.

### Fixed

- Fixed right-click behavior on charts.

## [0.0.1]

### Added

- Released the first version of Dravus Sensor Panel.

[0.0.5]: https://github.com/ynixt/dravus-sensor-panel/tree/v0.0.5
[0.0.4]: https://github.com/ynixt/dravus-sensor-panel/tree/v0.0.4
[0.0.3]: https://github.com/ynixt/dravus-sensor-panel/tree/v0.0.3
[0.0.2]: https://github.com/ynixt/dravus-sensor-panel/tree/v0.0.2
[0.0.1]: https://github.com/ynixt/dravus-sensor-panel/tree/v0.0.1
