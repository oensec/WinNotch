<div align="center">

<img src="winui-notch/Assets/winnotch-logo-full.png" width="220" alt="WinNotch" />

# WinNotch

**Dynamic Island for Windows** — live glance, media, calendar.

<br/>

<a href="https://github.com/oensec/WinNotch/releases/latest/download/WinNotch-Setup.exe">
  <img src="https://img.shields.io/badge/%F0%9F%93%A5%20Download%20WinNotch--Setup.exe-0A0A0C?style=for-the-badge&labelColor=111114&color=2F6BFF" alt="Download WinNotch-Setup.exe" />
</a>

<br/>

**One click install** · Windows 10 / 11 · Portable self-contained  
<sub>Alternative: <a href="https://github.com/oensec/WinNotch/releases/latest/download/WinNotch.zip">WinNotch.zip</a></sub>

</div>

<p align="center">
  <img src="docs/demo-expanded.png" width="820" alt="Expanded home with week calendar" />
</p>

<div align="center">
<img src="docs/demo-glance.png" width="860" alt="Glance" />
</div>

<div align="center">
<img src="docs/demo-media.png" width="860" alt="Media" />
</div>

| Expanded home | Now Playing |
|:---:|:---:|
| <img src="docs/demo-expanded.png" width="420" alt="Expanded" /> | <img src="docs/demo-media-expanded.png" width="420" alt="Media expanded" /> |

## What you get

- Top-of-screen island with clock, battery, weather  
- Dancing panda + EQ when music plays  
- Expand for home + week strip or Now Playing  
- Tray icon · Start with Windows · multi-monitor / DPI aware  

## Install

1. Download **[WinNotch-Setup.exe](https://github.com/oensec/WinNotch/releases/latest/download/WinNotch-Setup.exe)**  
2. Run it — installs to `%LocalAppData%\Programs\WinNotch`, adds Start Menu + autostart, then launches  
3. SmartScreen may appear → **More info** → **Run anyway**

No separate .NET install. Everything is bundled.

## Build from source

```powershell
cd winui-notch
dotnet build -c Release -p:Platform=x64
dotnet run -c Release -p:Platform=x64 --no-build
```

## License

MIT · [OenSec](https://github.com/oensec)
