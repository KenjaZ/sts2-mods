@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul

set "PKG=%~dp0"
for %%I in ("%PKG%..") do set "GAME=%%~fI"

echo ============================================
echo  Relic Trade - TEST BUILD installer
echo ============================================
echo.

if not exist "%PKG%payload\RelicTrade\RelicTrade.dll" (
    echo [ERROR] payload\RelicTrade is missing.
    pause
    exit /b 1
)

if not exist "%GAME%\SlayTheSpire2.exe" call :find_game
if not exist "%GAME%\SlayTheSpire2.exe" (
    echo [ERROR] Could not find SlayTheSpire2.exe.
    pause
    exit /b 1
)
for %%I in ("%GAME%") do set "GAME=%%~fI"

call :check_jmc
if not defined JMC_OK (
    echo.
    echo [ERROR] JmcModLib is required but was not found.
    echo.
    echo Subscribe to JmcModLib 1.10.0+ in the Steam Workshop
    echo ^(workshop id 3747526103^), enable it, then run install.bat again.
    echo.
    pause
    exit /b 1
)

tasklist /FI "IMAGENAME eq SlayTheSpire2.exe" 2>nul | find /I "SlayTheSpire2.exe" >nul
if not errorlevel 1 (
    echo [ERROR] The game is running. Close it first.
    pause
    exit /b 1
)

for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd_HHmmss"') do set "STAMP=%%i"
set "BACKUP=%PKG%backup\%STAMP%"
if not exist "%BACKUP%" mkdir "%BACKUP%"

echo Backing up Mods\RelicTrade ...
if exist "%GAME%\Mods\RelicTrade" (
    robocopy "%GAME%\Mods\RelicTrade" "%BACKUP%\RelicTrade" /E /NFL /NDL /NJH /NJS >nul
)

echo Backing up Mods\STS2-RitsuLib ...
if exist "%GAME%\Mods\STS2-RitsuLib" (
    robocopy "%GAME%\Mods\STS2-RitsuLib" "%BACKUP%\STS2-RitsuLib" /E /NFL /NDL /NJH /NJS >nul
)

echo Installing RelicTrade ...
robocopy "%PKG%payload\RelicTrade" "%GAME%\Mods\RelicTrade" /MIR /NFL /NDL /NJH /NJS >nul
if errorlevel 8 (
    echo [ERROR] Could not write Mods\RelicTrade.
    pause
    exit /b 1
)

echo Installing STS2-RitsuLib ...
robocopy "%PKG%payload\STS2-RitsuLib" "%GAME%\Mods\STS2-RitsuLib" /MIR /NFL /NDL /NJH /NJS >nul
if errorlevel 8 (
    echo [ERROR] Could not write Mods\STS2-RitsuLib.
    pause
    exit /b 1
)

if not exist "%GAME%\Mods\RelicTrade\RelicTrade.dll" (
    echo [ERROR] RelicTrade.dll was not installed.
    pause
    exit /b 1
)
if not exist "%GAME%\Mods\RelicTrade\RelicTrade.json" (
    echo [ERROR] RelicTrade.json was not installed.
    pause
    exit /b 1
)
if not exist "%GAME%\Mods\STS2-RitsuLib\STS2-RitsuLib.dll" (
    echo [ERROR] STS2-RitsuLib.dll was not installed.
    pause
    exit /b 1
)

> "%PKG%install_state.txt" echo BACKUP=%BACKUP%
>> "%PKG%install_state.txt" echo GAME=%GAME%

echo.
echo [DONE] Test build installed.
echo Game:   %GAME%
echo Backup: %BACKUP%
echo.
echo Test log:    %GAME%\RelicTradeTest\
echo Error file:  %GAME%\RelicTradeError_*.txt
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

:check_jmc
set "JMC_OK="
if exist "%GAME%\Mods\JmcModLib\JmcModLib.dll" set "JMC_OK=1"
for /d %%D in ("%GAME%\..\..\workshop\content\2868840\*") do (
    if exist "%%~fD\JmcModLib.dll" set "JMC_OK=1"
)
goto :eof
