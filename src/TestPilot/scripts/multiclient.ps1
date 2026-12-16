#Requires -Version 5.1
<#
.SYNOPSIS
    Slay the Spire 2 offline multi-client test harness (TestPilot bridge).

.DESCRIPTION
    Keeps several isolated game copies in sync: full-unlock profile, no leftover run,
    consistent mod list, then a host lobby and N joining clients.

.Actions
    prepare  Copy progress/prefs into each offline profile and delete current_run.save.
    mods     Enable/disable mods identically in every profile (game must be closed).
    start    Launch host (create -> standard), then launch clients with --fastmp=join.
    stop     Kill all copies, remove the test bridge and stale bridge instances.
    status   Print the current screen of every known client.

.EXAMPLE
    powershell -File src\TestPilot\scripts\multiclient.ps1 -Action prepare
    powershell -File src\TestPilot\scripts\multiclient.ps1 -Action mods -DisableMods SpireAdvisor
    powershell -File src\TestPilot\scripts\multiclient.ps1 -Action start
    powershell -File src\TestPilot\scripts\multiclient.ps1 -Action stop

.NOTES
    Profile roots:
      real saves : %APPDATA%\SlayTheSpire2\steam\<steamid>\profile1\saves   (read only)
      test copies: %APPDATA%\SlayTheSpire2\default\<clientId>\modded\profile1\saves
    The "modded" segment matters: a modded game never reads default\<id>\profile1\saves.
#>
[CmdletBinding()]
param(
    [ValidateSet('prepare', 'mods', 'start', 'stop', 'status')]
    [string] $Action = 'status',

    [int[]]  $ClientIds = @(1001, 1002, 1003, 1004),
    [int]    $HostClientId = 1001,
    [string] $Resolution = '1280x720',

    [string[]] $DisableMods = @('SpireAdvisor'),
    [string[]] $EnableMods  = @(),

    [switch] $NoLobby,
    [int]    $LaunchTimeoutSec = 90
)

$ErrorActionPreference = 'Stop'
Set-ExecutionPolicy -Scope Process Bypass -Force

$TestPilot = Split-Path -Parent $PSScriptRoot
. (Join-Path $TestPilot '_env.ps1')
. (Join-Path $TestPilot '_bridge.ps1')

$AppRoot  = Join-Path $env:APPDATA 'SlayTheSpire2'
$Game     = $env:STS2_GAME_DIR
$Exe      = Join-Path $Game 'SlayTheSpire2.exe'
$HostBtn  = 'RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/HostButton'
$StdBtn   = 'RootSceneContainer/MainMenu/Submenus/MultiplayerHostSubmenu/ButtonContainer/StandardButton'
$Abandon  = 'RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/AbandonButton'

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
    param([int] $ClientId)
    Join-Path $AppRoot "default\$ClientId\modded\profile1\saves"
}

function Get-ProfileSettings {
    param([int] $ClientId)
    Join-Path $AppRoot "default\$ClientId\settings.save"
}

function Wait-Screen {
    param([int] $ClientId, [string] $Want, [int] $TimeoutSec)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 1
        try {
            if ((Invoke-Call -Command screen -Player "$ClientId").screen -eq $Want) { return $true }
        } catch { }
    }
    return $false
}

# Plans are the preferred way to drive several actions: one JSON file, each step can
# carry its own "player", "timeout" and "optional". No PowerShell quoting involved.
function Invoke-Prepare {
    $steam = Get-SteamSaves
    if (-not $steam) { throw 'no real progress.save found under %APPDATA%\SlayTheSpire2\steam' }
    Write-Host "source profile: $steam"

    foreach ($id in $ClientIds) {
        $dst = Get-TestSaves -ClientId $id
        New-Item -ItemType Directory -Force $dst | Out-Null

        Copy-Item (Join-Path $steam 'progress.save') (Join-Path $dst 'progress.save') -Force
        $prefs = Join-Path $steam 'prefs.save'
        if (Test-Path $prefs) { Copy-Item $prefs (Join-Path $dst 'prefs.save') -Force }

        # A leftover run makes the next launch offer/auto-load "continue".
        Get-ChildItem $dst -Filter 'current_run.save*' -ErrorAction SilentlyContinue | Remove-Item -Force
        Write-Host ("profile {0}: progress copied, current_run removed" -f $id)
    }
}

function Invoke-Mods {
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
        throw 'close the game first: settings.save is rewritten on exit'
    }
    if ($DisableMods.Count -gt 0) {
        Set-ModEnabled -ModId $DisableMods -Enabled $false -ClientIds $ClientIds
    }
    if ($EnableMods.Count -gt 0) {
        Set-ModEnabled -ModId $EnableMods -Enabled $true -ClientIds $ClientIds
    }
}

function Invoke-Start {
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) { throw 'game copies already running; run -Action stop' }

    Install-Bridge
    Remove-Item (Join-Path $AppRoot 'bridge\instances\*.json') -Force -ErrorAction SilentlyContinue

    $hostArgs = @('--force-steam=off', "--clientId=$HostClientId", '--windowed', '--resolution', $Resolution, '--fastmp=host', '--log')
    Start-Process -FilePath $Exe -ArgumentList $hostArgs -WorkingDirectory $Game | Out-Null
    if (-not (Wait-Screen -ClientId $HostClientId -Want 'NMultiplayerSubmenu' -TimeoutSec $LaunchTimeoutSec)) {
        throw "host did not reach the multiplayer menu in ${LaunchTimeoutSec}s"
    }
    if ($NoLobby) { Write-Host 'host launched (no lobby created)'; return }

    # One plan walks the host into a fresh standard lobby: drop any saved co-op run,
    # press Host, press Standard, then wait until the UI is idle.
    Invoke-Plan @(
        @{ press = $Abandon; player = "$HostClientId"; timeout = 4; optional = $true },
        @{ press = 'ModalContainer/GenericPopup/VerticalPopup/YesButton'; player = "$HostClientId"; timeout = 4; optional = $true },
        @{ press = $HostBtn; player = "$HostClientId"; timeout = 8; optional = $true },
        @{ press = $StdBtn;  player = "$HostClientId"; timeout = 8; optional = $true },
        @{ wait = 'idle';    player = "$HostClientId"; timeout = 20 }
    )

    if (-not (Wait-Screen -ClientId $HostClientId -Want 'NCharacterSelectScreen' -TimeoutSec 30)) {
        throw 'host did not reach character select after Host -> Standard'
    }
    Write-Host 'host is waiting at character select'

    foreach ($id in $ClientIds | Where-Object { $_ -ne $HostClientId }) {
        $clientArgs = @('--force-steam=off', "--clientId=$id", '--windowed', '--resolution', $Resolution, '--fastmp=join', '--log')
        Start-Process -FilePath $Exe -ArgumentList $clientArgs -WorkingDirectory $Game | Out-Null
        if (-not (Wait-Screen -ClientId $id -Want 'NCharacterSelectScreen' -TimeoutSec $LaunchTimeoutSec)) {
            Write-Warning "client $id did not join (is the host still at character select?)"
        } else {
            Write-Host "client $id joined"
        }
    }
}
function Invoke-Stop {
    Stop-TestCopies
    Remove-Item (Join-Path $AppRoot 'bridge\instances\*.json') -Force -ErrorAction SilentlyContinue
    Write-Host 'all copies stopped, bridge instances cleared'
}

function Invoke-Status {
    $instances = Get-ChildItem (Join-Path $AppRoot 'bridge\instances') -ErrorAction SilentlyContinue |
        ForEach-Object { Get-Content $_.FullName -Raw | ConvertFrom-Json }
    foreach ($i in $instances) {
        try {
            $s = Invoke-Call -Command screen -Player ("{0}" -f $i.clientId)
            Write-Host ("{0}: {1} overlay={2} inRun={3}" -f $i.clientId, $s.screen, $s.overlay, $s.inRun)
        } catch {
            Write-Host ("{0}: unreachable" -f $i.clientId)
        }
    }
}

switch ($Action) {
    'prepare' { Invoke-Prepare }
    'mods'    { Invoke-Mods }
    'start'   { Invoke-Start }
    'stop'    { Invoke-Stop }
    'status'  { Invoke-Status }
}
