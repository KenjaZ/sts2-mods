@echo off
setlocal
chcp 65001 >nul

set "GAME=D:\Game\Steam\steamapps\common\Slay the Spire 2"
if not exist "%GAME%\SlayTheSpire2.exe" (
    set /p "GAME=Enter the Slay the Spire 2 folder: "
)
if not exist "%GAME%\SlayTheSpire2.exe" (
    echo Game executable not found.
    pause
    exit /b 1
)

if not exist "%GAME%\steam_appid.txt" (
    > "%GAME%\steam_appid.txt" echo 2868840
)

cd /d "%GAME%"
echo Starting local HOST (multiplayer menu; choose Load to resume a save) ...
start "" "SlayTheSpire2.exe" --fastmp=host --log --windowed --resolution 1280x720
exit /b 0
