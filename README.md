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

## Usage
Run `ConCon.exe`.

Click or right-click the speed readout on the taskbar to:
- Pick a specific adapter or `Auto (Active)`
- Switch between fixed units (`KB/s`, `MB/s`, `Kbps`, `Mbps`)
- Drag the `Size` percentage slider (`50%`–`100%`)
- Switch `Theme` between `Classic` and `Pixel`
- Toggle `Start with Windows`
- Exit

## Building from Source
Requires Windows with .NET Framework 4.x (built into Windows 10/11):

```powershell
.\build.ps1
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
