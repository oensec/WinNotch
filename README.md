# WinNotch

Floating notch for Windows — time, battery, weather, and media when something’s playing.

<p align="center">
  <img src="winui-notch/Assets/winnotch-logo.png" width="120" alt="WinNotch" />
</p>

Works on Windows 10/11. Built with WinUI 3.

## Install

From a [release](https://github.com/oensec/WinNotch/releases): download `DynamicNotch.exe` and run it.

Or from source:

```powershell
cd winui-notch
.\install.ps1
```

That copies it to `%LocalAppData%\Programs\DynamicNotch`, enables Start with Windows, and launches it.

Tray icon: show / hide / start with Windows / exit.

## Build

Needs .NET 8 and a Windows SDK.

```powershell
cd winui-notch
.\run.ps1
```

## License

MIT
