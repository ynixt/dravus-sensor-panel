# Design

## Context

The application collects readings through LibreHardwareMonitorLib. On Windows, it uses the separately installed PawnIO driver for privileged hardware access. Version 0.1.0 targets .NET 11 and ships as a portable build and a self-contained Windows x64 executable.

## Goals

Keep the sensor collection flow, document the Windows first-run prerequisite, and preserve the ability to open existing panel YAML files and edit them with the updated UI.

## Decisions

- Use LibreHardwareMonitorLib 0.9.6 with .NET 11.
- Map `SensorType.Timing` to the UnitsNet nanosecond unit in the existing collector so the reported value retains its magnitude and unit.
- Explain the official signed PawnIO installation in the README immediately after the download link. Users can install the driver before first launch or when upgrading.
- Store the panel format version as `sdk_version` in `sensorpanel.yaml`, independently of the application and .NET versions. Missing metadata defaults to SDK 1. SDK 2 is the current format.
- Register numbered migration files in `Services/PanelMigrations` and run the applicable steps in ascending order after confirmation. `V002_RebindHardwareSensors` visits grouped and ungrouped sensor items, prefers existing exact bindings, and matches missing references using hardware and sensor identity, source, type, and compatible units where available. Generated descriptions support older items with missing metadata. A legacy pair of identically named LPC readings for the same channel can recover its percentage control.
- Run migration during panel loading after sensor discovery. Import installs the YAML with its original SDK version so it goes through the same prompt. Accepting saves atomically and reloads the saved YAML. Declining opens the legacy panel with unresolved readings blank. Both manual and automatic saves advance the SDK version without running declined migrations.
- Update both CI builds to the .NET 11 SDK. Bundle the runtime in the Windows x64 executable and document the runtime prerequisite for the portable build. Set the project version to 0.1.0 and the Windows manifest version to 0.1.0.0.
- Use Avalonia 12.2.1, DataGrid 12.1.2, and the MIT-licensed TreeDataGrid.Avalonia 12.0.0 fork to retain the hierarchical editor without a license key. Bind the editor's type column directly to its enum, use the new window decoration API, and set two-way binding mode on the sensor picker bindings. Remove the retired Avalonia.Diagnostics package, which the app did not attach.
- Use ReactiveUI.Avalonia.Reactive 12.1.9 to retain System.Reactive integration. Update initialization, UI-thread scheduling, and property observation, and reference DynamicData 9.5.0 directly because ReactiveUI no longer supplies it.
- Use NAudio.Wasapi 3.3.0 directly for Windows volume readings. The collector skips the read when no default output device is available and disposes of the device and enumerator after each read.
- Use LiveCharts 2.2.0, Markdown.Avalonia 12.0.2, MessageBox.Avalonia 12.1.0, Microsoft.Extensions.DependencyInjection 11.0.0, TaskScheduler 2.12.2, UnitsNet 5.75.1, and YamlDotNet 18.1.0. Delegate the new YAML inspector parse methods to the wrapped inspector and retain alphabetical property order.
- Replace ImageSharp with Magick.NET-Q16-AnyCPU 15.1.1. Restrict decoding to supported image formats, apply EXIF orientation before removing the EXIF profile, and preserve transparency and 16-bit PNG data. PNG and WebP imports become PNG files. The other supported formats become JPEG files.

## Risks / Trade-offs

- Actual sensor availability depends on the machine. Build validation covers package and API compatibility. A Windows smoke test with PawnIO and supported hardware covers runtime collection.
- Image import writes only the first frame of animated input.

## Validation

- Build and publish both distributions with the .NET 11.0.100 SDK. Check the generated assembly reports version 0.1.0.0.
- Audit direct and transitive NuGet dependencies for the portable and Windows x64 distributions.
- Exercise reactive updates on the UI thread, group expansion in the editor, chart rendering, panel finder and chart form loading, existing YAML load and save, PNG import with alpha and 16-bit depth, and a Windows WASAPI volume reading.
