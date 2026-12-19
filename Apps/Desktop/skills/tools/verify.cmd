@echo off
rem Checks that everything works and writes verification\VERIFICATION.md. Double-click it, or run it from a terminal.
rem   verify.cmd          every check, about 3 minutes (the UI tests open the three apps on screen for about a
rem                       minute: leave the computer alone then)
rem   verify.cmd -Quick   every check except the UI tests
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0verify.ps1" %*
set code=%errorlevel%
rem Double-clicked (not typed in a terminal)? Keep the window open so the result can be read.
echo %cmdcmdline% | find /i "%~nx0" >nul
if not errorlevel 1 pause
exit /b %code%
