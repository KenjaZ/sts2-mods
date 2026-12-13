# Start the TeamRevive co-op test pair: host lobby first, then joiner.
#
# Flow (mirrors RelicTrade's start-local-both.bat, but without manual key presses):
#   1. install bridge if missing
#   2. start host 1001 (--fastmp=host) and walk it to the character-select lobby
#   3. only then start joiner 1002 (--fastmp=join) so the join cannot time out
#   4. print the bridge ports; the caller confirms characters via sts2-mcp
#
# Usage: .\scripts\start-test-pair.ps1 [-Restart]

param(
    [switch] $Restart
)

$ErrorActionPreference = 'Stop'

. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'

$script:HostClient = 1001
$script:JoinClient = 1002
$script:TempDir = 'D:\DSH Workspace\Mods\tools\temp'

function Get-LiveInstance([int] $clientId) {
    $dir = "$env:APPDATA\SlayTheSpire2\bridge\instances"
    Get-ChildItem $dir -Filter *.json -ErrorAction SilentlyContinue | ForEach-Object {
        $j = Get-Content $_.FullName -Raw | ConvertFrom-Json
        if ($j.clientId -eq $clientId -and (Get-Process -Id $j.pid -ErrorAction SilentlyContinue)) { $j }
    } | Select-Object -First 1
}

function Wait-LiveInstance([int] $clientId, [int] $timeoutSec = 240) {
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $inst = Get-LiveInstance $clientId
        if ($inst) { return $inst }
        Start-Sleep -Milliseconds 500
    }
    throw "client $clientId did not register a bridge within $timeoutSec seconds"
}

function Get-ScreenName([int] $clientId) {
    $player = if ($clientId -eq $script:HostClient) { $null } else { "$clientId" }
    try {
        if ($player) { $raw = & $script:Sts2Mcp call screen '{}' $player 2>$null | Out-String }
        else { $raw = & $script:Sts2Mcp call screen 2>$null | Out-String }
        if (-not $raw) { return $null }
        return ($raw | ConvertFrom-Json).screen
    } catch { return $null }
}

function Wait-Screen([int] $clientId, [string] $name, [int] $timeoutSec = 90) {
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $screen = Get-ScreenName $clientId
        if ($screen -eq $name) { return $true }
        Start-Sleep -Milliseconds 800
    }
    throw "client $clientId did not reach screen '$name' (last='$(Get-ScreenName $clientId)')"
}

function Ensure-Bridge {
    $dst = Join-Path $GameDir 'Mods\Sts2Bridge'
    if ((Test-Path (Join-Path $dst 'Sts2Bridge.dll')) -and (Test-Path (Join-Path $dst 'Sts2Bridge.json'))) {
        Write-Host 'bridge already installed, skipping'
        return
    }
    if (Get-LiveInstance $script:HostClient -or Get-LiveInstance $script:JoinClient) {
        throw 'bridge is incomplete but a copy is running; run Stop-TestCopies first'
    }
    Install-Bridge
}

function Invoke-Plan([string] $json) {
    $path = Join-Path $script:TempDir 'teamrevive-lobby-plan.json'
    Set-Content -Path $path -Value $json -Encoding ascii
    # Optional plan steps can fail on purpose; do not let native stderr abort the script.
    $old = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    & $script:Sts2Mcp plan $path 2>&1 | Out-Null
    $ErrorActionPreference = $old
}

if ($Restart) {
    Stop-TestCopies
    Start-Sleep -Seconds 2
}

Ensure-Bridge
Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 2

Write-Host "starting host $script:HostClient ..."
Start-Process -FilePath $GameExe -WorkingDirectory $GameDir -ArgumentList @(
    '--force-steam=off', "--clientId=$script:HostClient", '--windowed', '--resolution', '1280x720', '--fastmp=host', '--log'
)
$hostInst = Wait-LiveInstance $script:HostClient

Write-Host 'walking host to the character-select lobby ...'
Invoke-Plan @'
[
  {"press": "ModalContainer/ErrorPopup/VerticalPopup/YesButton", "player": "1001", "timeout": 4, "optional": true},
  {"press": "RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/AbandonButton", "player": "1001", "timeout": 4, "optional": true},
  {"press": "ModalContainer/GenericPopup/VerticalPopup/YesButton", "player": "1001", "timeout": 4, "optional": true},
  {"press": "RootSceneContainer/MainMenu/Submenus/MultiplayerSubmenu/ButtonContainer/HostButton", "player": "1001", "timeout": 6, "optional": true},
  {"press": "RootSceneContainer/MainMenu/Submenus/MultiplayerHostSubmenu/ButtonContainer/StandardButton", "player": "1001", "timeout": 6, "optional": true},
  {"wait": "idle", "player": "1001", "timeout": 20}
]
'@
Wait-Screen $script:HostClient 'NCharacterSelectScreen' 240
Write-Host 'host lobby is up.'

Write-Host "starting join $script:JoinClient ..."
Start-Process -FilePath $GameExe -WorkingDirectory $GameDir -ArgumentList @(
    '--force-steam=off', "--clientId=$script:JoinClient", '--windowed', '--resolution', '1280x720', '--fastmp=join', '--log'
)
$joinInst = Wait-LiveInstance $script:JoinClient
Wait-Screen $script:JoinClient 'NCharacterSelectScreen' 240

Write-Host ''
Write-Host 'both copies are on the character-select screen:'
Write-Host ("  host {0}  pid={1} port={2}" -f $hostInst.clientId, $hostInst.pid, $hostInst.port)
Write-Host ("  join {0}  pid={1} port={2}" -f $joinInst.clientId, $joinInst.pid, $joinInst.port)
Write-Host ''
Write-Host 'next: confirm both characters (sts2-mcp plan with ConfirmButton on 1001 and 1002), then start testing.'
