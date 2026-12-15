# Self-contained portable publish (bundles .NET + Windows App SDK), size-trimmed.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "publish\WinNotch-win-x64"
$zip = Join-Path $root "publish\WinNotch.zip"

Write-Host "Publishing WinNotch (self-contained, trimmed) → $out" -ForegroundColor Cyan

if (Test-Path $out) { Remove-Item -LiteralPath $out -Recurse -Force }

dotnet publish "$root\DynamicNotch.csproj" `
  -c Release `
  -p:Platform=x64 `
  -r win-x64 `
  --self-contained true `
  -p:WindowsAppSDKSelfContained=true `
  -p:PublishSingleFile=false `
  -p:PublishReadyToRun=false `
  -p:PublishTrimmed=true `
  -p:TrimMode=partial `
  -o $out

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-ChildItem $out -Recurse -Filter *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force

$assetsDst = Join-Path $out "Assets"
New-Item -ItemType Directory -Force -Path $assetsDst | Out-Null
Copy-Item (Join-Path $root "Assets\AppIcon.ico") (Join-Path $assetsDst "AppIcon.ico") -Force

if (Test-Path $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zip -CompressionLevel Optimal

$bytes = (Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum
Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host ("Folder: {0:N1} MB" -f ($bytes / 1MB))
Write-Host ("Zip:    {0:N1} MB  →  $zip" -f ((Get-Item $zip).Length / 1MB))
Write-Host "Run:    $out\WinNotch.exe"
Write-Host "(Single-file .exe is skipped — WinUI self-extract builds balloon; zip is the portable package.)"
