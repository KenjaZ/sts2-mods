@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul

set "PKG=%~dp0"
set "HAS_STATE="
if exist "%PKG%install_state.txt" (
    set "HAS_STATE=1"
    for /f "usebackq tokens=1,* delims==" %%A in ("%PKG%install_state.txt") do (
        if /I "%%A"=="BACKUP" set "BACKUP=%%B"
        if /I "%%A"=="GAME" set "GAME=%%B"
    )
)

if not defined GAME for %%I in ("%PKG%..") do set "GAME=%%~fI"
if not exist "%GAME%\SlayTheSpire2.exe" call :find_game
if not exist "%GAME%\SlayTheSpire2.exe" (
    echo [ERROR] Game folder not found.
    pause
    exit /b 1
)
for %%I in ("%GAME%") do set "GAME=%%~fI"

tasklist /FI "IMAGENAME eq SlayTheSpire2.exe" 2>nul | find /I "SlayTheSpire2.exe" >nul
if not errorlevel 1 (
    echo [ERROR] The game is running. Close it first.
    pause
    exit /b 1
)

if not defined HAS_STATE (
    echo [WARN] install_state.txt was not found.
    echo Removing Mods\RelicTrade only; Mods\STS2-RitsuLib is left untouched.
    if exist "%GAME%\Mods\RelicTrade" rmdir /s /q "%GAME%\Mods\RelicTrade"
    echo.
    echo [DONE] Removed Mods\RelicTrade - no backup state available.
    pause
    exit /b 0
)

echo Removing Mods\RelicTrade ...
if exist "%GAME%\Mods\RelicTrade" rmdir /s /q "%GAME%\Mods\RelicTrade"

echo Removing Mods\STS2-RitsuLib ...
if exist "%GAME%\Mods\STS2-RitsuLib" rmdir /s /q "%GAME%\Mods\STS2-RitsuLib"

if exist "%BACKUP%\RelicTrade" (
    echo Restoring Mods\RelicTrade ...
    robocopy "%BACKUP%\RelicTrade" "%GAME%\Mods\RelicTrade" /E /NFL /NDL /NJH /NJS >nul
)

if exist "%BACKUP%\STS2-RitsuLib" (
    echo Restoring Mods\STS2-RitsuLib ...
    robocopy "%BACKUP%\STS2-RitsuLib" "%GAME%\Mods\STS2-RitsuLib" /E /NFL /NDL /NJH /NJS >nul
)

del /q "%PKG%install_state.txt" >nul 2>nul

echo.
echo [DONE] Test build removed; previous mod folders restored.
echo Backup kept at: %BACKUP%
echo Delete the backup folder after confirming everything is fine.
echo.
pause
exit /b 0

:find_game
set "GAME="
for /f "usebackq delims=" %%S in (`powershell -NoProfile -Command "(Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath"`) do set "STEAM=%%S"
if defined STEAM if exist "%STEAM%\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=%STEAM%\steamapps\common\Slay the Spire 2" & goto :eof
if exist "%ProgramFiles(x86)%\Steam\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=%ProgramFiles(x86)%\Steam\steamapps\common\Slay the Spire 2" & goto :eof
if exist "%ProgramFiles%\Steam\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=%ProgramFiles%\Steam\steamapps\common\Slay the Spire 2" & goto :eof
if exist "D:\Steam\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=D:\Steam\steamapps\common\Slay the Spire 2" & goto :eof
if exist "D:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=D:\SteamLibrary\steamapps\common\Slay the Spire 2" & goto :eof
if exist "E:\SteamLibrary\steamapps\common\Slay the Spire 2\SlayTheSpire2.exe" set "GAME=E:\SteamLibrary\steamapps\common\Slay the Spire 2" & goto :eof
:ask_game
set /p "GAME=Enter the game folder that contains SlayTheSpire2.exe: "
for %%I in ("%GAME%") do set "GAME=%%~fI"
if not exist "%GAME%\SlayTheSpire2.exe" goto ask_game
goto :eof
