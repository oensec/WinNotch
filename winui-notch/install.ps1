# Install Dynamic Notch for the current user — auto-starts after login/reboot.
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "publish\DynamicNotch-win-x64"
$dest = Join-Path $env:LOCALAPPDATA "Programs\DynamicNotch"
$exe = Join-Path $dest "DynamicNotch.exe"
$settingsDir = Join-Path $env:LOCALAPPDATA "DynamicNotch"
$settingsFile = Join-Path $settingsDir "settings.json"

Write-Host "Building release publish…" -ForegroundColor Cyan
& "$root\publish.ps1"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Installing to $dest" -ForegroundColor Cyan
Get-Process DynamicNotch -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Copy-Item -Path (Join-Path $src "*") -Destination $dest -Recurse -Force

# Default settings: always start with Windows
New-Item -ItemType Directory -Force -Path $settingsDir | Out-Null
@{
  startWithWindows     = $true
  hoverPeek            = $true
  followCursorDisplay  = $true
} | ConvertTo-Json | Set-Content -Path $settingsFile -Encoding UTF8

# Registry Run key (HKCU) — starts after reboot / user login
$run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
New-Item -Path $run -Force | Out-Null
Set-ItemProperty -Path $run -Name "DynamicNotch" -Value "`"$exe`""

# Start Menu shortcut
$programs = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
New-Item -ItemType Directory -Force -Path $programs | Out-Null
$lnkPath = Join-Path $programs "WinNotch.lnk"
$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut($lnkPath)
$lnk.TargetPath = $exe
$lnk.WorkingDirectory = $dest
$lnk.IconLocation = (Join-Path $dest "Assets\AppIcon.ico")
$lnk.Description = "WinNotch — Mac-style island for Windows"
$lnk.Save()

Write-Host ""
Write-Host "Installed." -ForegroundColor Green
Write-Host "  App:      $exe"
Write-Host "  Autostart: ON (starts when you sign in)"
Write-Host "  Start Menu: Dynamic Notch"
Write-Host ""
Start-Process $exe
Write-Host "Launched. After restart it will open automatically."
