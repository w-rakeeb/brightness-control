<p align="center">
  <img src="src/BrightnessControl/assets/icon.svg" width="112" alt="Brightness Control logo">
</p>

<h1 align="center">Brightness Control</h1>

<p align="center">A compact Windows app for controlling multiple monitors independently through DDC/CI.</p>

<p align="center">
  <a href="https://brightness-control-ten.vercel.app"><strong>Website</strong></a>
  ·
  <a href="../../releases/latest"><strong>Download</strong></a>
</p>

## Screenshots

### Multi-monitor controls

![Brightness Control showing independent controls for two monitors](docs/images/brightness-control-main.jpg)

### Default and startup settings

![Brightness Control settings for saved defaults, startup reset, and factory reset](docs/images/brightness-control-settings.jpg)

## Features

- Automatically detects connected physical monitors.
- Reads monitor brand and model information from EDID.
- Creates a responsive control card for every detected display.
- Supports one, two, three, or larger multi-monitor setups.
- Changes hardware brightness live while dragging.
- Saves a separate personal default for each monitor.
- Supports optional startup reset using saved or factory defaults.
- Includes DDC/CI VCP and Windows brightness API fallbacks.
- Portable: no installation or administrator access required.

## Download

Download the portable executable from the repository's [Releases](../../releases/latest) page.

## Compatibility

- Windows 10 and Windows 11, 32-bit or 64-bit.
- Windows 7 SP1 and Windows 8.1 with .NET Framework 4.8 installed.
- External monitors with DDC/CI enabled.

HDMI, DisplayPort, and USB-C can carry DDC/CI, but some docks, KVMs, and adapters block it. Laptop-integrated displays and unsupported monitors may not expose hardware brightness through these APIs.

## Controls

- **Slider** — changes monitor hardware brightness live.
- **My default** — restores the brightness saved for that monitor.
- **Sync** — reads brightness changed with the monitor's physical controls.
- **Settings** — saves defaults and configures factory or startup reset behavior.

## Troubleshooting

If a monitor is detected but brightness is unavailable:

1. Enable DDC/CI in the monitor's on-screen menu.
2. Try a direct HDMI or DisplayPort connection.
3. Close other monitor-control software.
4. Select **Refresh** in Brightness Control.

## Build from source

Requirements:

- Windows
- Visual Studio 2022 Build Tools or Visual Studio with .NET desktop development
- .NET Framework 4.8 Developer Pack

```powershell
msbuild src\BrightnessControl\BrightnessControl.csproj /restore /p:Configuration=Release /p:Platform=AnyCPU
```

The executable is written to `src\BrightnessControl\bin\Release\net48\BrightnessControl.exe`.

## License

[MIT](LICENSE) © 2026 Wrakeeb
