@echo off
cd /d "%~dp0"
dotnet build -c Release -p:Platform=x64
if errorlevel 1 exit /b 1
start "" "%~dp0bin\x64\Release\net8.0-windows10.0.26100.0\win-x64\DynamicNotch.exe"
