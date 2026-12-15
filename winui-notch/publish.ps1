# Light publish — framework-dependent (~35MB folder / ~10MB zip).
# Requires on the PC: .NET 8 Desktop Runtime + Windows App Runtime 1.6.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "publish\WinNotch-win-x64"
$zip = Join-Path $root "publish\WinNotch.zip"

Write-Host "Publishing WinNotch (small / framework-dependent) → $out" -ForegroundColor Cyan

if (Test-Path $out) { Remove-Item -LiteralPath $out -Recurse -Force }

dotnet publish "$root\DynamicNotch.csproj" `
  -c Release `
  -p:Platform=x64 `
  -r win-x64 `
  --self-contained false `
  -p:WindowsAppSDKSelfContained=false `
  -p:PublishSingleFile=false `
  -p:PublishReadyToRun=false `
  -o $out

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$assetsDst = Join-Path $out "Assets"
New-Item -ItemType Directory -Force -Path $assetsDst | Out-Null
Copy-Item (Join-Path $root "Assets\AppIcon.ico") (Join-Path $assetsDst "AppIcon.ico") -Force

if (Test-Path $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zip -CompressionLevel Optimal

$bytes = (Get-ChildItem $out -Recurse -File | Where-Object { $_.Extension -ne '.pdb' } | Measure-Object Length -Sum).Sum
Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host ("Folder: {0:N1} MB" -f ($bytes / 1MB))
Write-Host ("Zip:    {0:N1} MB  →  $zip" -f ((Get-Item $zip).Length / 1MB))
Write-Host "Run:    $out\WinNotch.exe"
