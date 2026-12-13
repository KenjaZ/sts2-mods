@echo off
setlocal
chcp 65001 >nul

echo.
echo Starting HOST with a NEW Standard run, then CLIENT ...
call "%~dp0start-local-host-new.bat"
ping -n 4 127.0.0.1 >nul
call "%~dp0start-local-client.bat"
exit /b 0
