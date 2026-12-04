# ConCon

Minimal Windows 10 taskbar network speed monitor placed directly to the left of the system tray.

## Features
- Shows live upload (red `↑`) and download (green `↓`) speeds on the taskbar using the open-source **DotGothic16** pixel font (`Pixel` theme) or **IBM Plex Mono** (`Classic` theme), with a transparent background matching your Windows taskbar.
- Click or right-click the readout to open the chibi pixel-art menu to switch between adapters (`Auto (Active)`, `Wi-Fi`, `Tailscale`, `Bluetooth Network Connection`, or any active Ethernet/VPN adapter).
- Pick a fixed speed unit (`KB/s`, `MB/s`, `Kbps`, or `Mbps`) — the selected unit never switches automatically.
- Drag the `Size` slider (`50%`–`100%`, default `50%`) to resize the taskbar readout live.
- Switch between `Theme` -> `Pixel` (`DotGothic16` readout + chibi pixel menu) and `Theme` -> `Classic` (`IBM Plex Mono` readout + native Windows menu).
- Optional `Start with Windows` toggle (per-user registry Run entry, no administrator rights needed).
- Saves preferences in `settings.ini` beside `ConCon.exe` (or `%LocalAppData%\ConCon\settings.ini` if the app folder is read-only).

## Download & Install
1. Download the latest `ConCon-<version>.zip` from the **Releases** page on GitHub.
2. Extract the zip anywhere (keep `assets/fonts/` in the same folder as `ConCon.exe`).
3. Double-click `ConCon.exe` (if Windows SmartScreen prompts on the first run of an unsigned executable, choose **More info -> Run anyway**).

## Usage
Run `ConCon.exe`.

Click or right-click the speed readout on the taskbar to:
- Pick a specific adapter or `Auto (Active)`
- Switch between fixed units (`KB/s`, `MB/s`, `Kbps`, `Mbps`)
- Drag the `Size` percentage slider (`50%`–`100%`)
- Switch `Theme` between `Classic` and `Pixel`
- Toggle `Start with Windows`
- Exit

## Building & Packaging from Source
Requires Windows with .NET Framework 4.x (built into Windows 10/11):

```powershell
.\build.ps1
```

To build, run `--self-test`, and produce a portable release zip (`dist/ConCon-<version>.zip` + `dist/SHA256SUMS.txt`):

```powershell
.\scripts\package.ps1 -Version v1.0.0
```

Pushing a version tag (`v*`) automatically builds and publishes a GitHub Release via `.github/workflows/release.yml`:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## Project Structure
```text
src/
├── Program.cs                  Entrypoint & CLI self-test dispatch
├── AppController.cs            Application lifecycle & refresh timer
├── Core/                       Config, data models, network adapter sampling
├── Platform/                   Win32 P/Invoke, taskbar docking, startup, theme query
├── Rendering/                  Embedded OFL fonts, text readout renderer & chibi pixel art
├── UI/
│   ├── TaskbarWatcherForm.cs   System event / TaskbarCreated listener
│   ├── TaskbarWidgetForm.cs    Layered taskbar readout window
│   ├── ContextMenuBuilder.cs   Menu assembly & placement
│   ├── Controls/               Chibi header, pixel menu renderer, size slider
│   └── Themes/                 IWidgetTheme, ClassicTheme, PixelTheme, ThemeFactory
└── Diagnostics/
    └── SelfTestRunner.cs       Automated --self-test verification suite
```

## Open-Source Fonts
- **DotGothic16** (`assets/fonts/DotGothic16-Regular.ttf`) — SIL Open Font License 1.1 (`assets/fonts/DotGothic16-OFL.txt`)
- **IBM Plex Mono** (`assets/fonts/IBMPlexMono-Regular.ttf`) — SIL Open Font License 1.1 (`assets/fonts/IBMPlexMono-OFL.txt`)
