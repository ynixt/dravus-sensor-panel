# Dravus Sensor Panel
[![GitHub license](https://img.shields.io/github/license/ynixt/dravus-sensor-panel)](https://github.com/ynixt/dravus-sensor-panel/blob/master/LICENSE)
[![Download the latest stable release](https://img.shields.io/github/v/release/ynixt/dravus-sensor-panel?label=stable%20download)](https://github.com/ynixt/dravus-sensor-panel/releases/latest)
[![GitHub Actions Workflow Status](https://img.shields.io/github/actions/workflow/status/ynixt/dravus-sensor-panel/master.yml)](https://github.com/ynixt/dravus-sensor-panel/actions/workflows/master.yml)


Welcome to the **open source** solution to build amazing Sensor Panels!

<img
  src="./screenshots/screenshot-with-first-theme.jpg"
  width="612" width="360"/>

:warning: The App is in alpha version. Bugs may happen. :warning:

## Features

- Much info extracted using [Libre Hardware Monitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
- FPS extracted from [RivaTuner Statistics Server (RTSS)](https://www.guru3d.com/page/rivatuner-rtss-homepage/)
- Line charts
- Bar charts
- Unit of measurement conversion
- [Nice already made panels](https://github.com/topics/dravus-sensor-panel) that you can download and import!
- **Free**

## Not supported yet :weary:

- Gauge (Coming soon :clock10:)
- Linux/MacOS (Theoretically, it works, but I haven't had the opportunity to test it yet.)

## Download
Download the [latest stable release](https://github.com/ynixt/dravus-sensor-panel/releases/latest).

The portable build requires the [.NET 11 runtime](https://dotnet.microsoft.com/download/dotnet/11.0). The self-contained Windows x64 build includes it.

### Windows setup

**PawnIO is required on Windows** to read sensors that need direct hardware access. Libre Hardware Monitor replaced WinRing0 with PawnIO starting in version 0.9.5.

1. Open the [official PawnIO website](https://pawnio.eu/) and click **Download Now** to download `PawnIO_setup.exe`.
2. Run `PawnIO_setup.exe`, approve the Windows administrator prompt, and complete the installation using the official signed edition.
3. Open Dravus Sensor Panel and check that hardware readings appear in the sensor list.

## Contribute

Want to contribute? You are more than welcome :satisfied:

Did you find a bug? Please open an issue.

Do you want to open a PR? Nice! Our current stack is:
- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Avalonia 12](https://github.com/AvaloniaUI/Avalonia)

Enjoy!

## Screenshots

![image](./screenshots/edit%20panel.jpg)
![image](./screenshots/edit%20item.jpg)

