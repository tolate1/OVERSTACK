@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Windows.ps1" -Launch
if errorlevel 1 (
  echo Build failed. See Logs\windows-build.log.
  pause
  exit /b 1
)
