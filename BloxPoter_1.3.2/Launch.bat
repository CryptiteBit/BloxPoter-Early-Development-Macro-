@echo off
powershell -NoProfile -ExecutionPolicy Bypass -Command "& { $ErrorActionPreference = 'Stop'; try { & '%~dp0installer\Install.ps1' } catch { Add-Content -Path '%~dp0installer\launch-error.log' -Value ('[' + (Get-Date) + '] ' + $_.Exception.Message); Add-Content -Path '%~dp0installer\launch-error.log' -Value $_.ScriptStackTrace; exit 1 } }"
if errorlevel 1 (
    echo.
    echo BloxPoter failed to start. See installer\launch-error.log for details.
    echo.
    pause
)
