<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/banner-en-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/banner-en-light.svg">
  <img alt="HotEdges — Native hot zones for macOS &amp; Windows" src="docs/assets/banner-en-dark.svg" width="100%">
</picture>

<br>

[🇰🇷 한국어](README.md) &nbsp;·&nbsp; [Downloads](#downloads) &nbsp;·&nbsp; [Key Features](#key-features) &nbsp;·&nbsp; [Build & Run](#build--run) &nbsp;·&nbsp; [Architecture](#architecture) &nbsp;·&nbsp; [Windows Guide](Windows/README.md)

<br>

![macOS 14+](https://img.shields.io/badge/macOS-14%2B-4A5568?style=flat&logo=apple&logoColor=white)
![Swift 6](https://img.shields.io/badge/Swift-6-F05138?style=flat&logo=swift&logoColor=white)
![Windows 10 / 11 x64](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=flat)
![.NET 4.8 WPF](https://img.shields.io/badge/.NET-4.8%20WPF-512BD4?style=flat&logo=dotnet&logoColor=white)
[![Release v1.1.3](https://img.shields.io/badge/Release-v1.1.3-2EA043?style=flat)](https://github.com/sonic240612/HotEdges/releases/latest)

<br>

A native **Hot Zone** utility for **macOS & Windows** that extends classic Hot Corners to **all 4 corners + 4 edges**.

</div>

---

## Overview

| Item | macOS | Windows |
| --- | --- | --- |
| **Form Factor** | Native menu bar app (Swift / SwiftUI) | Native system tray app (C# / WPF) |
| **OS Support** | macOS 14+ (Apple Silicon) | Windows 10 / 11 (x64, built-in .NET Framework 4.8) |
| **Hot Zones** | 4 corners + 4 edges (8 zones total) | 4 corners + 4 edges (8 zones total) |
| **Modifier Keys** | `⌃ Control`, `⌥ Option`, `⇧ Shift`, `⌘ Command` | `Ctrl`, `Alt`, `Shift`, `Win` |
| **Multi-Monitor** | Per-display with shared-edge suppression | Per-display, shared-edge suppression & Per-Monitor DPI V2 |
| **Config Path** | `~/Library/Application Support/HotEdges/config.json` | `%APPDATA%\HotEdges\config.json` |

---

## Downloads

| Platform | File | Notes |
| --- | --- | --- |
| **macOS (Apple Silicon)** | [HotEdges-v1.1.3-macOS-arm64.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-macOS-arm64.zip) | macOS 14+ native menu bar app |
| **Windows (x64, Installer)** | [HotEdges-v1.1.3-Windows-x64-Setup.exe](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Setup.exe) | Wizard setup · Start Menu/Desktop shortcuts · Autostart · Uninstaller |
| **Windows (x64, Portable)** | [HotEdges-v1.1.3-Windows-x64-Portable.zip](https://github.com/sonic240612/HotEdges/releases/download/v1.1.3/HotEdges-v1.1.3-Windows-x64-Portable.zip) | Extract and run `HotEdges.exe` directly |

> Browse all releases on the [GitHub Releases page](https://github.com/sonic240612/HotEdges/releases).  
> Windows binaries are unsigned; if SmartScreen warns on first launch, choose **More info → Run anyway**.

---

## Key Features

- **8 Independent Screen Zones (4 Corners + 4 Edges)**
  - **Corners**: Top-Left, Top-Right, Bottom-Left, Bottom-Right (default `60 pt`)
  - **Edges**: Top, Bottom, Left, Right (default `45%` centered span, `3 pt` thickness)
  - Built-in corner deadzone padding prevents accidental edge triggers when aiming for corners.
- **Modifier-Scoped Multi-Rule Binding**
  - Bind multiple actions to the same corner or edge using distinct modifier combinations (or none at all).
  - **Require modifiers on zone entry** avoids accidental triggers when pressing shortcuts (`⌘W`, `Ctrl+W`, etc.) while already resting on an edge.
  - Configurable **dwell time** (`0 ms` instant up to `1000 ms`).
- **Live Geometry Preview & 1:1 Screen Overlay**
  - Real-time preview scaled to your primary display resolution showing corners, edges, and deadzones.
  - Toggle **Show on actual screen** for a click-through 1:1 overlay across connected displays.
- **Multi-Monitor & DPI Awareness**
  - Every connected display supports its own corners and edges independently.
  - Shared internal boundaries between adjacent monitors are ignored by default.
  - Windows version runs with Per-Monitor DPI Awareness V2 for mixed-DPI setups.
- **Rich Action Support**
  - **macOS built-in**: Mission Control, Application Windows, Show Desktop, Move Left/Right Space, Apps/Launchpad, Notification Center, Lock Screen, Display Sleep, Screen Saver, Quick Note, Toggle Dark Mode, Screenshots, Media & Volume controls.
  - **Windows built-in**: Task View, Window Switcher (`Ctrl+Alt+Tab`), Show Desktop (`Win+D`), Move Left/Right Virtual Desktop, Start Menu, Quick Settings (`Win+A`), Notification Center (`Win+N`), Lock Screen, Display Sleep, Screen Saver, Sticky Notes, Toggle Dark Mode, Screenshot Region (`Win+Shift+S`), Snipping Tool, Media & Volume controls.
  - **Cross-platform actions**: Custom keyboard shortcut sender (with key recorder), shell scripts (`zsh` / `PowerShell`), launch apps, open URLs/files/folders.
  - **macOS extras**: Apple `Shortcuts` and `AppleScript`.

---

## Build & Run

### macOS

#### Requirements
- macOS 14+
- Swift 6 / Xcode Command Line Tools

#### Test & Build
```zsh
# 1. Run core unit tests
./scripts/test.sh

# 2. Generate app icon (optional)
swift ./scripts/generate-icon.swift

# 3. Build release .app bundle
./scripts/build-app.sh release

# 4. Launch app
open dist/HotEdges.app
```

Move `dist/HotEdges.app` into `/Applications` for daily use.  
> **Permissions**: Accessibility permission (**System Settings → Privacy & Security → Accessibility**) is required for sending key shortcuts, switching Spaces, and opening Notification Center. After granting permission, **be sure to restart the app**. (When rebuilding, remove the old entry with `-`, re-add it, and restart.)

### Windows

#### Requirements
- Windows 10 / 11 (x64)
- Visual Studio 2022 Build Tools (Roslyn `csc.exe`) and `.NET Framework 4.8`

#### Test, Build & Package
```powershell
cd Windows

# 1. Run core unit tests
.\scripts\test.ps1

# 2. Generate app icon (optional)
.\scripts\generate-icon.ps1

# 3. Build standalone executable (dist\HotEdges.exe)
.\scripts\build.ps1 -Configuration release

# 4. Build Setup.exe installer and Portable.zip
.\scripts\build-installer.ps1 -Version 1.1.3
```

Silent installation is supported via:
```powershell
.\HotEdges-v1.1.3-Windows-x64-Setup.exe /S
```

---

## Architecture

```text
HotEdges/
├── docs/assets/                           # Adaptive dark/light README banner SVGs
├── Package.swift                          # macOS Swift Package manifest
├── Sources/
│   ├── HotEdgesDomain/                    # Platform-neutral macOS domain core
│   │   ├── Abstractions/                  # Core protocols (CoreProtocols)
│   │   ├── Defaults/                      # Defaults & constraints (AppDefaults)
│   │   ├── Engine/                        # Zone entry & dwell state machine (ZoneTriggerEngine)
│   │   ├── Geometry/                      # Coordinate primitives & ScreenGeometry hit-testing
│   │   ├── Helpers/                       # Shared domain helpers
│   │   ├── Mapping/                       # Virtual key display mapper (KeyCodeMapper)
│   │   ├── Models/                        # Domain models & metadata
│   │   └── Persistence/                   # Atomic JSON config load/save (ConfigStore)
│   ├── HotEdgesPlatform/                  # macOS bridges, key events, process runner & triple-checked Accessibility
│   ├── HotEdgesCore/                      # Re-export wrapper for HotEdgesDomain + HotEdgesPlatform
│   └── HotEdgesApp/                       # macOS SwiftUI menu bar app & overlay UI
│       ├── Abstractions/                  # App-layer protocols (AppProtocols)
│       ├── Constants/                     # UI constants (UIConstants)
│       ├── Helpers/                       # Coordinate mapper, panel factory & platform helpers
│       └── Views/                         # Modular SwiftUI views (tabs, rule cards, banners)
├── Tests/HotEdgesCoreTests/               # macOS unit tests (Domain, Platform, Accessibility)
├── Resources/                             # macOS app icon and Info.plist
├── scripts/                               # macOS test/build/icon scripts
└── Windows/
    ├── src/
    │   ├── HotEdgesCore/
    │   │   ├── Abstractions/              # IConfigStore, IActionExecutor, IScreenProvider, etc.
    │   │   ├── Models/                    # Domain models, metadata, defaults/constants
    │   │   ├── Geometry/                  # Coordinate primitives & ScreenGeometry hit-testing
    │   │   ├── Platform/                  # Win32 P/Invoke, SendInput, Registry, Shell implementations
    │   │   ├── ConfigStore.cs             # Atomic JSON config load/save
    │   │   ├── KeyCodeMapper.cs           # Virtual key display names & modifier/extended flags
    │   │   └── ZoneTriggerEngine.cs       # Zone entry, dwell timer & deduplication state machine
    │   ├── HotEdgesApp/
    │   │   ├── Abstractions/              # IPointerMonitor, IToastPresenter, IZoneOverlayPresenter
    │   │   ├── Helpers/                   # UI constants, DWM/overlay window & icon helpers
    │   │   ├── AppState.cs                # Interface-driven state coordinator
    │   │   ├── HotEdgesMonitor.cs         # Global mouse/keyboard hooks + fallback timer
    │   │   ├── SettingsWindow.cs          # Settings window shell (tab switching & wiring)
    │   │   ├── ZonesTabView.cs            # Zone map & rule editor tab
    │   │   ├── GeneralTabView.cs          # General, sensitivity & multi-monitor tab
    │   │   ├── RuleCardControl.cs         # Individual rule card
    │   │   ├── ActionDetailEditorFactory.cs # Per-action-kind editor factory
    │   │   ├── ScreenZoneMapControl.cs    # Interactive 8-zone screen map
    │   │   ├── ZoneGeometryPreviewControl.cs # Live zone & deadzone preview
    │   │   ├── ZoneOverlayManager.cs      # 1:1 click-through screen overlay
    │   │   ├── ToastWindow.cs             # Top HUD notification toast
    │   │   ├── TrayIconManager.cs         # System tray icon & context menu
    │   │   └── Theme.cs                   # Light/dark palette & shared control factories
    │   └── HotEdgesInstaller/             # Standalone Setup.exe / Uninstall.exe
    ├── tests/HotEdgesCoreTests/           # Windows Core unit tests
    └── scripts/                           # Windows test/build/installer scripts
```

---

## Troubleshooting

- **Reset configuration**: Quit HotEdges, delete `config.json`, and relaunch.
- **Prevent accidental edge triggers**: Lower the **edge length ratio** to `35–40%` or set a **dwell time** of `60–120 ms`.
- **Multi-monitor crossings**: Ensure **Ignore shared monitor edges** is enabled.

---

## Contributing

Bug reports, feature suggestions, and pull requests are welcome via [Issues](https://github.com/sonic240612/HotEdges/issues) and [Pull Requests](https://github.com/sonic240612/HotEdges/pulls).
