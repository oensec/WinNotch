<p align="center">
  <img src="winui-notch/Assets/winnotch-logo.png" width="96" alt="WinNotch" />
</p>

<h1 align="center">WinNotch</h1>

<p align="center">
  A Dynamic Island for Windows.<br/>
  Time, battery, weather — and media when something’s playing.
</p>

<p align="center">
  <a href="https://github.com/oensec/WinNotch/releases/latest"><strong>Download</strong></a>
  · Windows 10 / 11
</p>

<br/>

<p align="center">
  <img src="docs/demo-glance.png" width="820" alt="Collapsed glance — time, battery, weather" />
</p>

<p align="center">
  <img src="docs/demo-media.png" width="820" alt="Media mode — dancing panda and EQ" />
</p>

<p align="center">
  <img src="docs/demo-expanded.png" width="820" alt="Expanded home with week calendar" />
</p>

<p align="center">
  <img src="docs/demo-media-expanded.png" width="820" alt="Expanded Now Playing with calendar" />
</p>

## Features

- Collapsed glance: clock, battery, weather  
- Media mode with dancing panda + EQ when audio is playing  
- Expand for home view or Now Playing controls  
- Week strip, tray icon, Start with Windows  
- Scales to the active monitor / DPI  

## Install

1. Download `WinNotch.zip` from [Releases](https://github.com/oensec/WinNotch/releases/latest) (~30 MB)  
2. Extract and run `WinNotch.exe`  
3. Optional: tray → **Start with Windows**

Portable self-contained build — .NET and Windows App SDK are included. No separate runtime install.

First launch may show SmartScreen → **More info** → **Run anyway**.

## Build

Needs .NET 8 and a Windows SDK.

```powershell
cd winui-notch
dotnet build -c Release -p:Platform=x64
dotnet run -c Release -p:Platform=x64 --no-build
```

Publish:

```powershell
cd winui-notch
.\publish.ps1
```

## License

MIT
