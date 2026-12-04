<div align="center">
  <img src="assets/banner.svg" alt="ConCon Taskbar Monitor" width="460" />

  <p><b>Ultra-lightweight Windows 10/11 taskbar network speed monitor with live adapter switching, locked units, and Pixel / Classic themes.</b></p>

  <p>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=flat-square" alt="Platform" />
    <img src="https://img.shields.io/badge/Runtime-.NET%20Framework%204.x-512BD4?style=flat-square" alt="Runtime" />
    <img src="https://img.shields.io/badge/Themes-Pixel%20%2B%20Classic-FF7AA2?style=flat-square" alt="Themes" />
    <img src="https://img.shields.io/badge/Binary-~70%20KB%20Portable-10B981?style=flat-square" alt="Binary" />
    <a href="https://github.com/cNthnael/concon-netspeed/releases"><img src="https://img.shields.io/github/v/release/cNthnael/concon-netspeed?style=flat-square&color=F59E0B&label=Release" alt="Release" /></a>
  </p>

  <img src="assets/preview.svg" alt="ConCon Pixel and Classic Theme Preview" width="820" />
</div>

---

## ✨ Features

- **Native Taskbar Docking**: Docks transparently directly to the left of the system tray (`^` chevron) without admin rights, COM registration, or Explorer restarts, and adapts automatically to Windows light/dark taskbar themes, DPI changes, and Explorer restarts.
- **Dual Visual Themes (`Pixel` & `Classic`)**:
  - **Pixel** (default): Open-source **DotGothic16** pixel readout paired with a stepped-corner chibi pixel-art menu, mascot header, and heart checkmarks.
  - **Classic**: Open-source **IBM Plex Mono** readout paired with a clean native Windows context menu.
- **Color-Coded Arrows**: Crisp red upload (`↑`) and green download (`↓`) indicators across both themes for instant visual scanning.
- **Live Adapter Switching**: Switch seamlessly between `Auto (Active)` and any visible network connection matching Windows `Network Connections` (`Wi-Fi`, `Ethernet`, `Tailscale`, VPNs, etc.).
- **Locked Speed Units**: Choose `KB/s`, `MB/s`, `Kbps`, or `Mbps` — your chosen unit stays locked instead of jumping between units mid-session.
- **Live Draggable Size Slider (`50%`–`100%`)**: Drag or scroll-wheel the `Size` slider inside the menu (defaults to compact `50%`) to resize the taskbar readout live.
- **Portable & Zero-Bloat**: Compiles with the built-in Windows `csc.exe` into a ~70 KB executable with 64-bit `GetIPStatistics()` counters and `settings.ini` persistence.

---

## 🚀 Quick Start

### Option 1 — Download Portable Release (Recommended)
1. Download the latest `ConCon-<version>.zip` from [**GitHub Releases**](https://github.com/cNthnael/concon-netspeed/releases).
2. Extract the archive anywhere (keep the `assets\fonts\` folder beside `ConCon.exe`).
3. Double-click `ConCon.exe` *(if Windows SmartScreen prompts on first launch of an unsigned executable, click **More info → Run anyway**)*.

### Option 2 — Build From Source
Requires Windows 10/11 (uses the built-in `.NET Framework 4.x` `csc.exe` — no Visual Studio or SDK install needed):

```powershell
git clone https://github.com/cNthnael/concon-netspeed.git
cd concon-netspeed
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\ConCon.exe
```

---

## 🎛️ Controls & Configuration

Click or left/right-click the speed readout on your taskbar to open the menu:

| Control | Action |
|---|---|
| **Adapters** | Pick `Auto (Active)` or a specific adapter (`Wi-Fi`, `Tailscale`, Ethernet, etc.) |
| **Units** | Lock display to `KB/s`, `MB/s`, `Kbps`, or `Mbps` |
| **Size Slider** | Drag (`50%`–`100%`) or scroll mouse wheel (`±5%`) to resize live |
| **Theme** | Toggle between `Pixel` (`DotGothic16`) and `Classic` (`IBM Plex Mono`) |
| **Start with Windows** | Adds/removes a per-user `HKCU\...\Run` startup entry (no admin needed) |

Preferences are stored in `settings.ini` right beside `ConCon.exe` (falling back to `%LocalAppData%\ConCon\settings.ini` if the folder is read-only):

```ini
AdapterId=AUTO
Unit=Mbps
RefreshMs=1000
ScalePercent=50
Theme=Pixel
```

---

## 📁 Directory Structure

```text
concon-netspeed/
├── build.ps1                         # Zero-SDK compiler script using Windows csc.exe
├── assets/
│   ├── ConCon.ico                    # Multi-resolution chibi mascot executable icon
│   ├── banner.svg                    # README vector brand banner
│   ├── preview.svg                   # Theme showcase graphic
│   └── fonts/                        # DotGothic16 & IBM Plex Mono TTFs + OFL-1.1 texts
├── scripts/
│   ├── fetch-fonts.ps1               # Downloads SIL OFL-1.1 fonts if missing
│   ├── generate-icon.ps1             # Generates multi-size ConCon.ico
│   └── package.ps1                   # Builds, self-tests, and zips dist/ConCon-<ver>.zip
├── .github/workflows/
│   └── release.yml                   # Automated GitHub Release workflow on v* tags
└── src/
    ├── Program.cs                    # Entrypoint, single-instance Mutex & --self-test flag
    ├── AppController.cs              # ApplicationContext lifecycle & refresh timer
    ├── Core/                         # Config, data models, network adapter sampling
    ├── Platform/                     # Win32 P/Invoke, taskbar docking, startup, theme query
    ├── Rendering/                    # OFL font loader, text readout renderer & chibi pixel art
    ├── UI/
    │   ├── TaskbarWatcherForm.cs     # TaskbarCreated / display / theme event listener
    │   ├── TaskbarWidgetForm.cs      # Layered transparent taskbar readout window
    │   ├── ContextMenuBuilder.cs     # Menu assembly & screen-bounds placement
    │   ├── Controls/                 # Chibi header, pixel menu renderer, size slider
    │   └── Themes/                   # IWidgetTheme, ClassicTheme, PixelTheme, ThemeFactory
    └── Diagnostics/
        └── SelfTestRunner.cs         # Automated --self-test verification suite
```

---

## 📦 Packaging & Releases

Build, run `--self-test`, and package a portable zip (`dist/ConCon-<version>.zip` + `dist/SHA256SUMS.txt`) locally:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1 -Version v1.0.0
```

Pushing a version tag (`v*`) automatically triggers `.github/workflows/release.yml` on `windows-latest` to compile, run all self-tests, and publish the GitHub Release:

```powershell
git tag v1.0.1
git push origin v1.0.1
```

---

## 🙏 Open-Source Fonts & Credits

- **[DotGothic16](https://github.com/google/fonts/tree/main/ofl/dotgothic16)** (`assets/fonts/DotGothic16-Regular.ttf`) — SIL Open Font License 1.1
- **[IBM Plex Mono](https://github.com/google/fonts/tree/main/ofl/ibmplexmono)** (`assets/fonts/IBMPlexMono-Regular.ttf`) — SIL Open Font License 1.1

---

<p align="center"><sub>Crafted by <b>-rave</b></sub></p>
