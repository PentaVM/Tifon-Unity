@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0Compilar.ps1"
if errorlevel 1 (pause & exit /b 1)
explorer.exe "%~dp0Build"
