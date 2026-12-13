#Requires -Version 5.1
<#
.SYNOPSIS
    RelicTrade 3-player co-op scenario (repro helper for the Agent, not shipped).

.DESCRIPTION
    Drives TestPilot (sts2-mcp + Sts2Bridge) over three offline copies and exercises
    repeated trades at a rest site, including a deliberate duplicate-relic failure.

    Profiles 1001/1002/1003 must carry full-unlock progress in
    %APPDATA%\SlayTheSpire2\default\<id>\modded\profile1\saves\progress.save
    (modded subfolder matters). InfiniteTrades is read from the global
    %APPDATA%\SlayTheSpire2\mods\config\RelicTrade.json.

    Overlay handling: this script asks the bridge to classify the screen and uses its
    fallback (skip > cancel > select) for whitelisted vanilla screens. It never
    hand-picks/dismisses a mod or event screen by itself.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File src\RelicTrade\scripts\e2e\3p-trade.ps1
#>
[CmdletBinding()]
param(
    [string[]] $ClientIds = @('1001', '1002', '1003'),
    [switch]   $NoLaunch,
    [switch]   $KeepOpen,
    [int]      $Gold = 3000
)

$ErrorActionPreference = 'Stop'
Set-ExecutionPolicy -Scope Process Bypass -Force

$ModsRoot  = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)))
$TestPilot = Join-Path $ModsRoot 'src\TestPilot'
. (Join-Path $TestPilot '_env.ps1')
. (Join-Path $TestPilot '_bridge.ps1')

$Cfg = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot '3p-trade.config.json'), [System.Text.Encoding]::UTF8) | ConvertFrom-Json
$Out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$Game = $env:STS2_GAME_DIR
$LogDir = Join-Path $Game 'RelicTradeTest'
$HostId = $ClientIds[0]

$Pool = @{
    '1001' = @('STRAWBERRY','PEAR','OLD_COIN','VAJRA','PERMAFROST','TOY_BOX','ANCHOR','KIFUDA','LOOMING_FRUIT','ICE_CREAM','MYSTIC_LIGHTER','SWORD_OF_STONE','BYRDPIP','MINIATURE_TENT')
    '1002' = @('STRAWBERRY','PEAR','OLD_COIN','VAJRA','PERMAFROST','TOY_BOX','HAND_DRILL','SAND_CASTLE','FESTIVE_POPPER','MANGO','MYSTIC_LIGHTER','KIFUDA','SWORD_OF_STONE','MINIATURE_TENT')
    '1003' = @('STRAWBERRY','PEAR','OLD_COIN','GREMLIN_HORN','GIRYA','PUMPKIN_CANDLE','LIZARD_TAIL','MYSTIC_LIGHTER','SWORD_OF_STONE','SAND_CASTLE','TOY_BOX','KIFUDA','BYRDPIP')
}

$script:CommitBase = 0

function Log { param([string]$m) Write-Host ("== " + $m) -ForegroundColor Cyan }

function Wait-Until {
    param([scriptblock]$Probe, [string]$What, [int]$TimeoutSec = 30)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 1
        try { $v = & $Probe; if ($v) { return $v } } catch { }
    }
    throw "timeout waiting for $What"
}

function Wait-Screen {
    param([string]$Id, [string]$Want, [int]$TimeoutSec = 90)
    for ($i = 0; $i -lt $TimeoutSec; $i++) {
        Start-Sleep -Seconds 2
        try { if ((Invoke-BridgeJson -Command screen -Player $Id -TimeoutSec 8).screen -eq $Want) { return $true } } catch { }
    }
    return $false
}

function Get-Texts { param([string]$Id) (Invoke-BridgeJson -Command texts -Payload @{ max = 30 } -Player $Id).texts }

function Test-TradeOption {
    param([string]$Id)
    $want = $Cfg.tradeOption[0]
    [bool]((Get-Texts -Id $Id) | Where-Object { $_.text -eq $want })
}

# Let the bridge resolve vanilla screens (rewards / card select / ftue). Never click a
# screen ourselves unless the fallback refuses it.
function Resolve-Overlay {
    param([string]$Id)
    for ($i = 0; $i -lt 6; $i++) {
        $s = Invoke-BridgeJson -Command screen -Player $Id
        if ($s.screen -eq 'NRestSiteRoom' -and -not $s.overlay) { return }
        $c = Invoke-BridgeJson -Command classify -Player $Id
        if (-not $c.known -or $c.actions.Count -eq 0) {
            $f = Invoke-BridgeJson -Command fallback -Payload @{ pick = 1 } -Player $Id
            if ($f.did -eq 'none') { Log ("[{0}] overlay left alone: {1}" -f $Id, $f.note); return }
            Start-Sleep -Seconds 1
            continue
        }
        $r = Invoke-BridgeJson -Command fallback -Payload @{ pick = 1 } -Player $Id
        Log ("[{0}] fallback {1} on {2}" -f $Id, $r.did, $r.screen)
        Start-Sleep -Seconds 1
    }
}

function Enter-RestSite {
    Invoke-BridgeJson -Command console -Payload @{ command = 'room RestSite' } -Player $HostId | Out-Null
    Start-Sleep -Seconds 5
    foreach ($id in $ClientIds) { Resolve-Overlay -Id $id }
}

function Ensure-TradeOption {
    param([string]$Id)
    if (Test-TradeOption -Id $Id) { return }
    Log "trade option missing on $Id -> re-entering rest site"
    Enter-RestSite
    if (-not (Test-TradeOption -Id $Id)) { throw "no trade option on $Id even after re-entering" }
}

function Get-LogFile {
    param([string]$Id)
    $inst = Get-ChildItem "$env:APPDATA\SlayTheSpire2\bridge\instances" | ForEach-Object { Get-Content $_.FullName -Raw | ConvertFrom-Json }
    $procId = ($inst | Where-Object { "$($_.clientId)" -eq $Id }).pid
    Get-ChildItem $LogDir | Where-Object { $_.Name -match "_$procId`_" } | Select-Object -First 1
}

function Get-CommitCount {
    $f = Get-LogFile -Id $HostId
    if (-not $f) { return 0 }
    @(Get-Content $f.FullName | Select-String -Pattern '"trade_commit_host"').Count
}

function Get-LastAbort {
    $f = Get-LogFile -Id $HostId
    (Get-Content $f.FullName | Select-String -Pattern '"trade_abort_local"' | Select-Object -Last 1).Line
}

function Get-MyTarget {
    param([string]$Id, [string]$Relic)
    (Invoke-BridgeJson -Command targets -Player $Id).targets |
        Where-Object { $_.kind -eq 'relic_slot' -and $_.id -like 'rt_my_*' -and $_.data.relic -eq $Relic } |
        Select-Object -First 1
}

function Save-Shot {
    param([string]$Id, [string]$Name)
    $r = Invoke-BridgeJson -Command screenshot -Payload @{ maxWidth = 1280 } -Player $Id
    [System.IO.File]::WriteAllBytes((Join-Path $Out "$Name-$Id.png"), [Convert]::FromBase64String($r.data))
}

function Open-TradeWindow {
    param([string]$Initiator, [string]$Target, [string]$Name)
    Ensure-TradeOption -Id $Initiator
    Ensure-TradeOption -Id $Target

    $opt = $Cfg.tradeOption[0]
    # expectText: refuse to click if the resolved button's text changed.
    Invoke-BridgeJson -Command press -Payload @{ text = $opt; expectText = $opt } -Player $Initiator | Out-Null
    Start-Sleep -Seconds 2
    $pickId = "rt_pick_$Target"
    Wait-Until -What "$pickId" -TimeoutSec 15 -Probe {
        [bool]((Invoke-BridgeJson -Command targets -Player $Initiator).targets | Where-Object { $_.id -eq $pickId })
    } | Out-Null
    Invoke-BridgeJson -Command press -Payload @{ id = $pickId } -Player $Initiator | Out-Null
    Start-Sleep -Seconds 3

    Wait-Until -What "invite on $Target" -TimeoutSec 15 -Probe {
        [bool]((Invoke-BridgeJson -Command targets -Player $Target).targets | Where-Object { $_.id -eq 'rt_invite_accept' })
    } | Out-Null
    Invoke-BridgeJson -Command press -Payload @{ id = 'rt_invite_accept' } -Player $Target | Out-Null
    Start-Sleep -Seconds 3

    foreach ($id in @($Initiator, $Target)) {
        Wait-Until -What "trade window on $id" -TimeoutSec 15 -Probe {
            [bool]((Invoke-BridgeJson -Command targets -Player $id).targets | Where-Object { $_.id -eq 'rt_confirm' })
        } | Out-Null
    }
}

function Invoke-Trade {
    param([string]$Initiator, [string]$Target, [string]$GiveRelic, [string]$TakeRelic, [string]$Name)

    Log "[$Name] $Initiator -> $Target : $GiveRelic <-> $TakeRelic"
    Open-TradeWindow -Initiator $Initiator -Target $Target -Name $Name

    $mine = Get-MyTarget -Id $Initiator -Relic $GiveRelic
    $theirs = Get-MyTarget -Id $Target -Relic $TakeRelic
    if (-not $mine -or -not $theirs) { throw "[$Name] relic slot not found ($GiveRelic / $TakeRelic)" }

    Invoke-BridgeJson -Command press -Payload @{ id = $mine.id } -Player $Initiator | Out-Null
    Invoke-BridgeJson -Command press -Payload @{ id = $theirs.id } -Player $Target | Out-Null
    Start-Sleep -Seconds 2
    Save-Shot -Id $Initiator -Name "$Name-selected"
    Save-Shot -Id $Target -Name "$Name-selected"

    $before = Get-CommitCount
    Invoke-BridgeJson -Command press -Payload @{ id = 'rt_confirm' } -Player $Initiator | Out-Null
    Start-Sleep -Milliseconds 700
    Invoke-BridgeJson -Command press -Payload @{ id = 'rt_confirm' } -Player $Target | Out-Null

    for ($i = 0; $i -lt 20; $i++) {
        Start-Sleep -Seconds 1
        if ((Get-CommitCount) -gt $before) { Log "[$Name] committed"; return $true }
    }
    throw "[$Name] no commit within 20s"
}

# ------------------------------------------------------------------ main

if (-not $NoLaunch) {
    Log 'launching 3 copies'
    Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 2
    Remove-Item "$env:APPDATA\SlayTheSpire2\bridge\instances\*.json" -Force -ErrorAction SilentlyContinue

    Start-Process -FilePath (Join-Path $Game 'SlayTheSpire2.exe') -WorkingDirectory $Game -ArgumentList @('--force-steam=off', "--clientId=$HostId", '--windowed', '--resolution', '1280x720', '--fastmp=host', '--log')
    Wait-Screen -Id $HostId -Want 'NMultiplayerSubmenu' -TimeoutSec 90 | Out-Null

    $abandon = (Invoke-BridgeJson -Command buttons -Player $HostId).buttons | Where-Object { $_.text -eq $Cfg.abandon[0] } | Select-Object -First 1
    if ($abandon) {
        Invoke-BridgeJson -Command press -Payload @{ id = $abandon.id } -Player $HostId | Out-Null
        Start-Sleep -Seconds 2
        $yes = (Invoke-BridgeJson -Command buttons -Player $HostId).buttons | Where-Object { $_.type -eq 'NPopupYesNoButton' -and $_.text -eq $Cfg.yes[0] } | Select-Object -First 1
        if ($yes) { Invoke-BridgeJson -Command press -Payload @{ id = $yes.id } -Player $HostId | Out-Null; Start-Sleep -Seconds 2 }
    }

    Invoke-BridgeJson -Command press -Payload @{ id = 'RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/HostButton' } -Player $HostId | Out-Null
    Start-Sleep -Seconds 2
    Invoke-BridgeJson -Command press -Payload @{ id = 'RootSceneContainer/MainMenu/Submenus/MultiplayerHostSubmenu/ButtonContainer/StandardButton' } -Player $HostId | Out-Null
    Start-Sleep -Seconds 3

    foreach ($id in $ClientIds | Select-Object -Skip 1) {
        Start-Process -FilePath (Join-Path $Game 'SlayTheSpire2.exe') -WorkingDirectory $Game -ArgumentList @('--force-steam=off', "--clientId=$id", '--windowed', '--resolution', '1280x720', '--fastmp=join', '--log')
        if (-not (Wait-Screen -Id $id -Want 'NCharacterSelectScreen' -TimeoutSec 90)) { throw "client $id did not join" }
    }

    Log 'pick characters 0/1/2'
    $pick = @{ $ClientIds[0] = 0; $ClientIds[1] = 1; $ClientIds[2] = 2 }
    foreach ($id in $ClientIds) {
        $chars = (Invoke-BridgeJson -Command buttons -Payload @{ includeDisabled = $true } -Player $id).buttons |
            Where-Object { $_.type -eq 'NCharacterSelectButton' -and $_.enabled } | Sort-Object x
        Invoke-BridgeJson -Command press -Payload @{ id = $chars[$pick[$id]].id } -Player $id | Out-Null
        Start-Sleep -Milliseconds 800
    }
    foreach ($id in $ClientIds) {
        $c = (Invoke-BridgeJson -Command buttons -Payload @{ match = 'Confirm' } -Player $id).buttons | Select-Object -First 1
        if (-not $c) { throw "$id has no Confirm button (locked character?)" }
        Invoke-BridgeJson -Command press -Payload @{ id = $c.id } -Player $id | Out-Null
    }
    Start-Sleep -Seconds 8

    Log 'rest site + gold + relic pool'
    Enter-RestSite
    foreach ($id in $ClientIds) {
        Invoke-BridgeJson -Command console -Payload @{ command = "gold $Gold" } -Player $id | Out-Null
        foreach ($relic in $Pool[$id]) {
            Invoke-BridgeJson -Command console -Payload @{ command = "relic add $relic" } -Player $id | Out-Null
        }
    }
    Start-Sleep -Seconds 3
    Save-Shot -Id $HostId -Name '00-restsite'
}

Log 'T1 Common'
Invoke-Trade -Initiator $ClientIds[0] -Target $ClientIds[1] -GiveRelic 'ANCHOR' -TakeRelic 'FESTIVE_POPPER' -Name 'T1-common' | Out-Null
Log 'after T1 the trade option should come back by itself (InfiniteTrades + tent)'
Start-Sleep -Seconds 2
$back1 = Test-TradeOption -Id $ClientIds[0]
Write-Host ("  host option back: {0}" -f $back1) -ForegroundColor $(if ($back1) { 'Green' } else { 'Red' })
$back2 = Test-TradeOption -Id $ClientIds[1]
Write-Host ("  client2 option back: {0}" -f $back2) -ForegroundColor $(if ($back2) { 'Green' } else { 'Red' })

Log 'T2 Uncommon (client3 has no tent)'
Invoke-Trade -Initiator $ClientIds[0] -Target $ClientIds[2] -GiveRelic 'PERMAFROST' -TakeRelic 'GREMLIN_HORN' -Name 'T2-uncommon' | Out-Null

Log 'T3 Rare'
Invoke-Trade -Initiator $ClientIds[0] -Target $ClientIds[1] -GiveRelic 'ICE_CREAM' -TakeRelic 'MANGO' -Name 'T3-rare' | Out-Null

Log 'T4 duplicate failure probe'
Open-TradeWindow -Initiator $ClientIds[0] -Target $ClientIds[1] -Name 'T4-dup'
$a = Get-MyTarget -Id $ClientIds[0] -Relic 'STRAWBERRY'
$b = Get-MyTarget -Id $ClientIds[1] -Relic 'VAJRA'
Invoke-BridgeJson -Command press -Payload @{ id = $a.id } -Player $ClientIds[0] | Out-Null
Invoke-BridgeJson -Command press -Payload @{ id = $b.id } -Player $ClientIds[1] | Out-Null
Start-Sleep -Seconds 2
Invoke-BridgeJson -Command press -Payload @{ id = 'rt_confirm' } -Player $ClientIds[0] | Out-Null
Start-Sleep -Milliseconds 700
Invoke-BridgeJson -Command press -Payload @{ id = 'rt_confirm' } -Player $ClientIds[1] | Out-Null
Start-Sleep -Seconds 4
$abort = Get-LastAbort
if ($abort -match 'PostTradeDuplicate') { Log 'T4 failed as expected' } else { Write-Warning "unexpected T4 result: $abort" }
Save-Shot -Id $ClientIds[0] -Name 'T4-failure'

foreach ($id in $ClientIds) {
    $s = Invoke-BridgeJson -Command state -Payload @{ detail = 'full' } -Player $id
    $me = $s.players | Where-Object { $_.me }
    Write-Host ("  {0}: gold={1} relics={2}" -f $id, $me.gold, $me.relics.Count)
}

if (-not $KeepOpen -and -not $NoLaunch) {
    Log 'stopping copies'
    Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Stop-Process -Force
}
