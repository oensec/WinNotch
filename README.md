<p align="center">
  <img src="winui-notch/Assets/winnotch-logo.png" width="140" alt="WinNotch — Windows Dynamic Island notch logo" />
</p>

<h1 align="center">WinNotch</h1>

<p align="center">
  <strong>Dynamic Island / Dynamic Notch for Windows 10 &amp; 11</strong><br/>
  A Mac-style floating notch with live media, weather, battery, and calendar — WinUI 3.
</p>

<p align="center">
  <a href="#install">Install</a> ·
  <a href="#features">Features</a> ·
  <a href="#build-from-source">Build</a> ·
  <a href="#controls">Controls</a> ·
  <a href="#license">License</a>
</p>

<p align="center">
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows&logoColor=white" />
  <img alt="WinUI 3" src="https://img.shields.io/badge/WinUI%203-Windows%20App%20SDK-5C2D91?style=flat-square" />
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white" />
  <img alt="C#" src="https://img.shields.io/badge/C%23-239120?style=flat-square&logo=csharp&logoColor=white" />
  <img alt="MIT License" src="https://img.shields.io/badge/license-MIT-22c55e?style=flat-square" />
  <img alt="Version 1.0.0" src="https://img.shields.io/badge/version-1.0.0-0ea5e9?style=flat-square" />
</p>

---

## What is WinNotch?

**WinNotch** is an open-source **Dynamic Island for Windows** (also called a **Dynamic Notch** or **Mac-style notch**). It sits at the top center of your screen like Apple’s Dynamic Island — media controls when Spotify (or any SMTC player) is playing, plus time, battery, weather, and a week calendar when idle.

Built with **C#**, **WinUI 3**, and the **Windows App SDK**. Lightweight tray app, Start with Windows, multi-monitor aware.

> Keywords: Windows Dynamic Island, Dynamic Notch Windows, Mac notch for Windows, WinUI 3 desktop widget, Spotify notch, system tray utility.

## Why WinNotch?

Most “notch” apps are full-screen overlays or heavy Electron shells. WinNotch is:

- **Notch-only window** — never blocks the whole desktop  
- **True Mac silhouette** — flat top, concave shoulders, sealed bezel  
- **Always on top**, hidden from Alt+Tab / taskbar  
- **Auto-starts** after reboot (on by default)

| Collapsed | Expanded |
| --- | --- |
| Time · Battery · Weather | Clean home + week strip |
| Dancing panda + EQ when music plays | Now Playing (SMTC) + transport |
| Hover peek, then click to open | Esc / mouse-leave to collapse |

## Features

- **Mac-style Dynamic Notch** geometry for Windows 10/11  
- **System Media Transport Controls** — Spotify, browser players, and more  
- **Live glance** — clock, charging battery, Open-Meteo weather  
- **Tray + Start with Windows** — show/hide/exit; survives reboot  
- **Hover peek** — soft grow on hover, full expand on click  
- **Multi-monitor** — follows the display under your cursor  
- **Low-idle footprint** — animation timers only while media plays  

## Install

**Recommended (auto-start after reboot):**

```powershell
cd winui-notch
.\install.ps1
```

Installs to `%LocalAppData%\Programs\DynamicNotch`, enables **Start with Windows**, adds a Start Menu shortcut, and launches WinNotch.

**From a GitHub Release:** download `DynamicNotch-win-x64.zip` → extract → run `DynamicNotch.exe`.

Tray: Show / Hide / Start with Windows / Exit. Esc hides to tray when collapsed.

## Build from source

**Requirements:** Windows 10/11 · [.NET 8 SDK](https://dotnet.microsoft.com/download) · Visual Studio Build Tools / Windows SDK

```powershell
cd winui-notch
.\run.ps1
```

Publish a release folder:

```powershell
cd winui-notch
.\publish.ps1
```

Output: `winui-notch/publish/DynamicNotch-win-x64/`

## Controls

| Action | Result |
| --- | --- |
| Click collapsed notch | Expand |
| Hover collapsed notch | Peek |
| Esc / leave expanded | Collapse |
| Esc when collapsed | Hide to tray |
| Right-click notch | Quick menu |
| Tray double-click | Show notch |

## Project structure

```
WinNotch/
├── README.md
├── LICENSE
├── winui-notch/          # WinUI 3 app (C#)
│   ├── Controls/         # Notch + expanded panel
│   ├── Services/         # Media, weather, battery, tray, settings
│   ├── Helpers/          # Geometry + window chrome
│   ├── Assets/           # WinNotch logo + icons
│   ├── install.ps1
│   └── publish.ps1
└── WinNotch-logo-transparent.png
```

## Settings

`%LocalAppData%\DynamicNotch\settings.json`

| Key | Default | Meaning |
| --- | --- | --- |
| `startWithWindows` | `true` | Launch at Windows sign-in |
| `hoverPeek` | `true` | Grow on hover |
| `followCursorDisplay` | `true` | Center on cursor’s monitor |

## Roadmap

- [ ] Volume / brightness drag on the collapsed pill  
- [ ] Clipboard glance  
- [ ] Next-meeting countdown  
- [ ] Signed installer (MSIX / Inno)

## SEO / discoverability (for maintainers)

Suggested GitHub **About** description:

> Dynamic Island for Windows — Mac-style Dynamic Notch with Spotify media, weather, battery & calendar. WinUI 3 · C# · open source.

Suggested **Topics** (Settings → Topics):

`windows` `dynamic-island` `dynamic-notch` `winui3` `csharp` `dotnet` `desktop` `spotify` `system-tray` `windows-11` `windows-10` `mac-notch` `open-source`

## Contributing

Issues and PRs welcome. Keep the notch light — prefer island “moments” over heavy dashboards.

## License

MIT — see [LICENSE](LICENSE).

---

<p align="center">
  <sub>WinNotch · Dynamic Island for Windows · Made with WinUI 3</sub>
</p>
