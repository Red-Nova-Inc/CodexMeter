@echo off
if exist "%~dp0CodexMeter.exe" (
  start "" "%~dp0CodexMeter.exe" --demo-en
) else if exist "%~dp0src\CodexMeter.exe" (
  start "" "%~dp0src\CodexMeter.exe" --demo-en
) else (
  echo Build src\Build.ps1 first, or download the portable release.
  pause
)
