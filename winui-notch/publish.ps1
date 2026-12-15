# Production publish — single-file self-contained exe
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "publish\DynamicNotch-win-x64"

Write-Host "Publishing Dynamic Notch → $out" -ForegroundColor Cyan

if (Test-Path $out) { Remove-Item -LiteralPath $out -Recurse -Force }

dotnet publish "$root\DynamicNotch.csproj" `
  -c Release `
  -p:Platform=x64 `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o $out

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Tray icon next to the exe (loaded at runtime from Assets\)
$assetsSrc = Join-Path $root "Assets"
$assetsDst = Join-Path $out "Assets"
New-Item -ItemType Directory -Force -Path $assetsDst | Out-Null
Copy-Item (Join-Path $assetsSrc "AppIcon.ico") (Join-Path $assetsDst "AppIcon.ico") -Force

$exe = Join-Path $out "DynamicNotch.exe"
Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "Run:  $exe"
Write-Host ("Size: {0:N1} MB" -f ((Get-Item $exe).Length / 1MB))
