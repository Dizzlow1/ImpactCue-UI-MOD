@echo off
setlocal
cd /d "%~dp0"
echo ImpactCue-UI-MOD 2.0.3 - release build
where pwsh.exe >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    pwsh.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-ImpactCue.ps1"
) else (
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-ImpactCue.ps1"
)
set ERR=%ERRORLEVEL%
echo.
if not "%ERR%"=="0" echo Build failed with exit code %ERR%.
pause
exit /b %ERR%
