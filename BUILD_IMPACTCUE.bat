@echo off
pwsh.exe -NoProfile -File "%~dp0Build-ImpactCue.ps1" %*
exit /b %errorlevel%
