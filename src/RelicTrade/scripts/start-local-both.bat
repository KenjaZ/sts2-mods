@echo off
setlocal
chcp 65001 >nul

echo.
echo [1/2] Starting HOST in multiplayer menu.
echo       In the host window choose Load and resume your save.
echo       Wait until the host is in the lobby, then press any key here.
echo.
call "%~dp0start-local-host.bat"
pause
echo.
echo [2/2] Starting CLIENT and joining the loaded save ...
call "%~dp0start-local-client.bat"
exit /b 0
