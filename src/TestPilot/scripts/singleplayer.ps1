#Requires -Version 5.1
<#
.SYNOPSIS
    Slay the Spire 2 offline single-player test harness (TestPilot bridge).

.DESCRIPTION
    One isolated offline game copy for solo mod testing:
    full-unlock profile, no leftover run, windowed 1280x720, consistent mod list,
    and an optional walk from the main menu into a fresh standard run.

.Actions
    prepare  Copy progress/prefs into the offline profile, delete current_run.save,
             and force fullscreen=false in that profile's settings.save.
    mods     Enable/disable mods in the profile (game must be closed).
    start    Launch the single test copy to the main menu (windowed, --log).
    run      start + walk: 单人模式 -> 标准模式 -> 角色选择 -> 确认 -> 等待进入 run。
    stop     Kill all game copies, remove the test bridge and stale bridge instances.
    status   Print the current screen of the test copy.

.EXAMPLE
    powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action prepare
    powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action mods -EnableMods YourMod
    powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action run
    powershell -File src\TestPilot\scripts\singleplayer.ps1 -Action stop

.NOTES
    Profile root (modded game):
      %APPDATA%\SlayTheSpire2\default\<clientId>\modded\profile1\saves
    Real Steam saves are only read (progress/prefs copy source), never written.
#>
[CmdletBinding()]
param(
    [ValidateSet('prepare', 'mods', 'start', 'run', 'stop', 'status')]
    [string] $Action = 'status',

    [int]    $ClientId = 1004,
    [string] $Resolution = '1280x720',

    [string[]] $DisableMods = @('SpireAdvisor'),
    [string[]] $EnableMods  = @(),
    [string[]] $EnableBridge = @('Sts2Bridge'),

    [int]    $LaunchTimeoutSec = 90
)

$ErrorActionPreference = 'Stop'
Set-ExecutionPolicy -Scope Process Bypass -Force

$TestPilot = Split-Path -Parent $PSScriptRoot
. (Join-Path $TestPilot '_env.ps1')
. (Join-Path $TestPilot '_bridge.ps1')

$AppRoot = Join-Path $env:APPDATA 'SlayTheSpire2'
$Game    = $env:STS2_GAME_DIR
$Exe     = Join-Path $Game 'SlayTheSpire2.exe'

$SoloBtn   = 'RootSceneContainer/MainMenu/MainMenuTextButtons/SingleplayerButton'
$StdBtn    = 'RootSceneContainer/MainMenu/Submenus/SingleplayerSubmenu/ButtonContainer/StandardButton'
$CharBtn   = 'RootSceneContainer/MainMenu/Submenus/CharacterSelectScreen/CharSelectButtons/ButtonContainer/CharSelectButton'
$ConfirmBtn = 'RootSceneContainer/MainMenu/Submenus/CharacterSelectScreen/ConfirmButton'

function Get-SteamSaves {
    $root = Join-Path $AppRoot 'steam'
    if (-not (Test-Path $root)) { throw "no steam profile folder: $root" }
    # 优先用 Steam 的 modded 进度（以 Mod 模式玩过的当前进度）；普通 profile1 可能停在旧版本，
    # 拷过去会触发版本迁移，把新增内容变成"待揭示的历史节点"。找不到 modded 再退回普通 profile1。
    $candidates = foreach ($steamId in (Get-ChildItem $root -Directory)) {
        Join-Path $steamId.FullName 'modded\profile1\saves'
        Join-Path $steamId.FullName 'profile1\saves'
    }
    $candidates |
        Where-Object { Test-Path (Join-Path $_ 'progress.save') } |
        Select-Object -First 1
}

function Get-TestSaves {
    Join-Path $AppRoot "default\$ClientId\modded\profile1\saves"
}

function Get-ProfileSettings {
    Join-Path $AppRoot "default\$ClientId\settings.save"
}

function Set-ProfileWindowed {
    $path = Get-ProfileSettings
    if (-not (Test-Path $path)) { Write-Host ("profile settings not found yet (will be created on first launch): " + $path); return }
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
        Write-Warning 'game is running: close it before editing settings.save'; return
    }
    $settings = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $settings | Add-Member -NotePropertyName fullscreen -NotePropertyValue $false -Force
    $settings | ConvertTo-Json -Depth 20 | Set-Content -Path $path -Encoding UTF8
    Write-Host ("profile {0}: fullscreen=false" -f $ClientId)
}

function Wait-Screen {
    param([string] $Want, [int] $TimeoutSec)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 1
        try {
            $s = Invoke-Call -Command screen -Player "$ClientId"
            if ($s.screen -eq $Want) { return $true }
        } catch { }
    }
    return $false
}

function Wait-Ready {
    param([int] $TimeoutSec)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 1
        try {
            $s = Invoke-Call -Command screen -Player "$ClientId"
            if ($s.screen) { return $s }
        } catch { }
    }
    return $null
}

function Wait-InRun {
    param([int] $TimeoutSec)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 1
        try {
            $s = Invoke-Call -Command screen -Player "$ClientId"
            if ($s.inRun) { return $s }
        } catch { }
    }
    return $null
}

function Press-Id {
    param([string] $Id)
    for ($i = 0; $i -lt 12; $i++) {
        try {
            $r = Invoke-Call -Command press -Json ('{"id":"' + $Id + '"}') -Player "$ClientId"
            if ($r.pressed) { return $true }
        } catch { }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

function Invoke-Prepare {
    $steam = Get-SteamSaves
    if (-not $steam) { throw 'no real progress.save found under %APPDATA%\SlayTheSpire2\steam' }
    Write-Host "source profile: $steam"

    $dst = Get-TestSaves
    New-Item -ItemType Directory -Force $dst | Out-Null
    Copy-Item (Join-Path $steam 'progress.save') (Join-Path $dst 'progress.save') -Force
    $prefs = Join-Path $steam 'prefs.save'
    if (Test-Path $prefs) { Copy-Item $prefs (Join-Path $dst 'prefs.save') -Force }

    # A leftover run makes the next launch offer/auto-load "continue".
    Get-ChildItem $dst -Filter 'current_run.save*' -ErrorAction SilentlyContinue | Remove-Item -Force
    Write-Host ("profile {0}: progress copied, current_run removed" -f $ClientId)
    Set-ProfileWindowed
}

function Invoke-Mods {
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
        throw 'close the game first: settings.save is rewritten on exit'
    }
    if ($DisableMods.Count -gt 0) {
        Set-ModEnabled -ModId $DisableMods -Enabled $false -ClientIds @($ClientId)
    }
    if ($EnableMods.Count -gt 0) {
        Set-ModEnabled -ModId $EnableMods -Enabled $true -ClientIds @($ClientId)
    }
}

function Invoke-Start {
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) { throw 'game already running; run -Action stop' }

    # fresh solo run: never start at "continue" of an older test run
    $dst = Get-TestSaves
    if (Test-Path $dst) {
        Get-ChildItem $dst -Filter 'current_run.save*' -ErrorAction SilentlyContinue | Remove-Item -Force
    }
    Set-ProfileWindowed

    Install-Bridge
    if ($EnableBridge.Count -gt 0) {
        Set-ModEnabled -ModId $EnableBridge -Enabled $true -ClientIds @($ClientId)
    }
    Remove-Item (Join-Path $AppRoot 'bridge\instances\*.json') -Force -ErrorAction SilentlyContinue

    $args = @('--force-steam=off', "--clientId=$ClientId", '--windowed', '--resolution', $Resolution, '--log')
    Start-Process -FilePath $Exe -ArgumentList $args -WorkingDirectory $Game | Out-Null

    $s = Wait-Ready -TimeoutSec $LaunchTimeoutSec
    if (-not $s) { throw "game did not become reachable in ${LaunchTimeoutSec}s" }
    Write-Host ("single test copy {0}: screen={1} inRun={2}" -f $ClientId, $s.screen, $s.inRun)
}

function Invoke-Run {
    Invoke-Start
    $s = Invoke-Call -Command screen -Player "$ClientId"
    if ($s.inRun) {
        Write-Host 'already in a run; start a fresh one manually or use -Action prepare before start'
        return
    }
    if ($s.screen -ne 'NMainMenu') {
        $s = Wait-Ready -TimeoutSec 20
    }

    if (-not (Press-Id $SoloBtn)) { throw 'could not press 单人模式 (is a saved run blocking the menu? run -Action prepare)' }
    Start-Sleep -Milliseconds 800
    if (-not (Press-Id $StdBtn)) { throw 'could not press 标准模式' }
    if (-not (Wait-Screen -Want 'NCharacterSelectScreen' -TimeoutSec 20)) { throw 'character select did not open' }
    Press-Id $CharBtn | Out-Null
    Start-Sleep -Milliseconds 600
    if (-not (Press-Id $ConfirmBtn)) { throw 'could not confirm character select' }
    $s = Wait-InRun -TimeoutSec 30
    if (-not $s) { throw 'run did not start after confirm' }
    Write-Host ("single run started: screen={0} room={1} floor={2}" -f $s.screen, $s.room, $s.floor)
}

function Invoke-Stop {
    Stop-TestCopies
    Remove-Item (Join-Path $AppRoot 'bridge\instances\*.json') -Force -ErrorAction SilentlyContinue
    Write-Host 'single copy stopped, bridge instances cleared'
}

function Invoke-Status {
    try {
        $s = Invoke-Call -Command screen -Player "$ClientId"
        Write-Host ("{0}: screen={1} overlay={2} inRun={3} room={4}" -f $ClientId, $s.screen, $s.overlay, $s.inRun, $s.room)
    } catch {
        Write-Host ("{0}: unreachable" -f $ClientId)
    }
}

switch ($Action) {
    'prepare' { Invoke-Prepare }
    'mods'    { Invoke-Mods }
    'start'   { Invoke-Start }
    'run'     { Invoke-Run }
    'stop'    { Invoke-Stop }
    'status'  { Invoke-Status }
}
