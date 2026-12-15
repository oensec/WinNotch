$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "Building Dynamic Notch (WinUI 3)..." -ForegroundColor Cyan
dotnet build -c Release -p:Platform=x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Launching..." -ForegroundColor Cyan
dotnet run -c Release -p:Platform=x64 --no-build
