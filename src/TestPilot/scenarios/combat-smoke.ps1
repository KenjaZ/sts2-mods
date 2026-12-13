# Generic single-player combat smoke for TestPilot (no mod-specific logic).
# Flow: ensure in combat -> use one potion -> play playable cards -> end turns ->
# finish the fight -> skip rewards -> report PASS/FAIL.
# Usage:  .\combat-smoke.ps1 [-MaxTurns 6]
param([int]$MaxTurns = 6)

Set-ExecutionPolicy -Scope Process Bypass -Force
. 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'

$script:steps = @()
function Step([string]$msg) { Write-Host ("[combat-smoke] " + $msg); $script:steps += $msg }
# Native argument passing eats unescaped quotes; escape them like the CLI examples do.
function Esc([string]$s) { return $s.Replace('"', '\"') }
function CallRaw([string]$cmd, [string]$json) { return (& $Sts2Mcp call $cmd (Esc $json) 2>&1 | Out-String) }
function CallJson([string]$cmd, [string]$json) {
    $raw = CallRaw $cmd $json
    try { return ($raw | ConvertFrom-Json) } catch { return $null }
}
function HasProp($obj, [string]$name) { return ($null -ne $obj) -and ($obj.PSObject.Properties.Name -contains $name) }
function InCombat($state) { return (HasProp $state 'combat') -and ($null -ne $state.combat) }

$failures = 0
function Check([bool]$ok, [string]$what) {
    if ($ok) { Step ("PASS  " + $what) } else { Step ("FAIL  " + $what); $script:failures++ }
}

# 1) ensure a fight is running
$screen = CallJson 'screen' '{}'
if (-not $screen -or $screen.screen -ne 'NCombatRoom') {
    Step "not in combat, jumping: room Monster"
    & $Sts2Mcp plan "$TestPilotRoot\plans\09_combat.json" 2>&1 | Out-Null
    Start-Sleep -Seconds 1
}
$wait = CallJson 'wait_for' '{"kind":"my_turn","timeoutSeconds":25}'
if (-not ($wait -and $wait.ok -eq $true)) { $wait = CallJson 'wait_for' '{"kind":"my_turn","timeoutSeconds":15}' }
Check ($wait -and $wait.ok -eq $true) "player turn reached"
# keep the smoke run alive so the whole flow can be observed (never used by mod tests)
& $Sts2Mcp plan "$TestPilotRoot\plans\13_godmode.json" 2>&1 | Out-Null

# 2) potion once (if any)
$state = CallJson 'state' '{"detail":"summary"}'
$potions = @()
if (HasProp $state 'players') { $potions = @($state.players[0].potions) }
$potionUsed = $false
if ($potions.Count -gt 0) {
    $res = CallRaw 'potion' '{"action":"use","index":0}'
    if ($res -match 'needs a target') { $res = CallRaw 'potion' '{"action":"use","index":0,"target":0}' }
    if ($res -match 'needs a target') { $res = CallRaw 'potion' '{"action":"use","index":0,"ally":0}' }
    Step ("potion use -> " + (($res -replace '\s+',' ').Trim()))
    $potionUsed = ($res -match '"used"')
}
Check ($potionUsed -or $potions.Count -eq 0) "potion step"

# 3) play cards / end turns
$turns = 0
while ($turns -lt $MaxTurns) {
    $state = CallJson 'state' '{"detail":"summary"}'
    if (-not (InCombat $state)) { break }
    if ($state.combat.side -ne 'Player') {
        $wait = CallJson 'wait_for' '{"kind":"my_turn","timeoutSeconds":20}'
        if (-not ($wait -and $wait.ok -eq $true)) { break }
        $state = CallJson 'state' '{"detail":"summary"}'
        if (-not (InCombat $state)) { break }
    }

    $playedThisTurn = 0
    for ($k = 0; $k -lt 12; $k++) {
        $state = CallJson 'state' '{"detail":"summary"}'
        if (-not (InCombat $state)) { break }
        if ($state.combat.side -ne 'Player') { break }
        $hand = @($state.combat.hand)
        if ($hand.Count -eq 0) { break }
        $pick = $null
        foreach ($c in $hand) {
            if ($c.playable -ne $true) { continue }
            if ($null -eq $c.cost -or $c.cost -eq 'X') { continue }
            if ([int]$c.cost -gt [int]$state.combat.energy) { continue }
            if ($c.target -eq 'AnyEnemy' -or $c.target -eq 'Self' -or $c.target -eq 'AllEnemies' -or $c.target -eq 'RandomEnemy') { $pick = $c; break }
        }
        if ($null -eq $pick) { break }
        $cardIndex = $pick.index
        if ($null -eq $cardIndex) { $cardIndex = $pick.i }
        $json = '{"handIndex":' + $cardIndex + '}'
        if ($pick.target -eq 'AnyEnemy') { $json = '{"handIndex":' + $cardIndex + ',"target":0}' }
        $res = CallRaw 'play_card' $json
        if ($res -notmatch '"played"') { Step ("play failed: " + (($res -replace '\s+',' ').Trim())); break }
        $playedThisTurn++
        Start-Sleep -Milliseconds 350
    }
    Step ("turn " + ($turns + 1) + ": played " + $playedThisTurn + " card(s), energy=" + $state.combat.energy + " hand=" + @($state.combat.hand).Count)

    & $Sts2Mcp call end_turn '{}' 2>&1 | Out-Null
    $wait = CallJson 'wait_for' '{"kind":"my_turn","timeoutSeconds":25}'
    $turns++
    if (-not ($wait -and $wait.ok -eq $true)) { break }   # fight over or stuck
}

# 4) finish the fight if still running
$state = CallJson 'state' '{"detail":"summary"}'
if (InCombat $state) {
    Step "fight still running after $turns turn(s); finishing with kill all"
    & $Sts2Mcp plan "$TestPilotRoot\plans\10_victory.json" 2>&1 | Out-Null
    Start-Sleep -Seconds 1
}
$state = CallJson 'state' '{"detail":"summary"}'
Check (-not (InCombat $state)) "combat ended"

# 5) rewards: classify + fallback skip
Start-Sleep -Milliseconds 800
$cls = CallJson 'classify' '{}'
if ($cls -and $cls.kind -eq 'rewards') {
    $fb = CallJson 'fallback' '{}'
    Step ("rewards: " + $fb.did)
    Check ($fb.did -eq 'skip') "rewards skipped"
} else {
    Step ("no rewards screen (screen=" + $cls.screen + ")")
}

$state = CallJson 'state' '{"detail":"summary"}'
$hp = if (HasProp $state 'players' -and $state.players.Count -gt 0) { $state.players[0].hp } else { '?' }
Step ("final screen=" + $state.screen + " room=" + $state.room + " hp=" + $hp)
Check ($state.screen -eq 'NMapScreen' -or $state.screen -eq 'NCombatRoom') "back on map/run"

if ($script:failures -eq 0) {
    Write-Host "[combat-smoke] RESULT: PASS"
    exit 0
} else {
    Write-Host ("[combat-smoke] RESULT: FAIL (" + $script:failures + ")")
    exit 1
}
