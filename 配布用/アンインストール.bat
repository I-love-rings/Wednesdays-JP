@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0WednesdaysJP_install.ps1" -Uninstall %*
pause
