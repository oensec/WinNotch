# Production publish — self-contained x64 folder
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "publish\DynamicNotch-win-x64"

Write-Host "Publishing Dynamic Notch → $out" -ForegroundColor Cyan

dotnet publish "$root\DynamicNotch.csproj" `
  -c Release `
  -p:Platform=x64 `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=false `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o $out

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Ensure icon assets land next to the exe for tray loading
$assetsSrc = Join-Path $root "Assets"
$assetsDst = Join-Path $out "Assets"
New-Item -ItemType Directory -Force -Path $assetsDst | Out-Null
Copy-Item (Join-Path $assetsSrc "AppIcon.ico") (Join-Path $assetsDst "AppIcon.ico") -Force

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "Run:  $out\DynamicNotch.exe"
Write-Host "Zip this folder for GitHub Releases."
