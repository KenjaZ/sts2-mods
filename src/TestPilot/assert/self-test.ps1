# Offline self-test for the assertion library (no game / no CLI needed).
Set-ExecutionPolicy -Scope Process Bypass -Force
. "$PSScriptRoot\TestPilotAssert.ps1"

$mock = [pscustomobject]@{
    combat = [pscustomobject]@{
        side    = 'Player'
        players = @([pscustomobject]@{
            hp     = 80
            powers = @(
                [pscustomobject]@{ name = 'Downed'; amount = 1; BarCurrent = 80 },
                [pscustomobject]@{ name = 'Poison'; amount = 5 }
            )
        })
        hand    = @([pscustomobject]@{ i = 0; name = 'Strike' })
    }
}

$failures = 0
function Check($ok, $what) {
    if ($ok) { Write-Host ("PASS  " + $what) } else { Write-Host ("FAIL  " + $what); $script:failures++ }
}

Check ((Tp-Get 'combat.side' -State $mock) -eq 'Player') 'Tp-Get dot path'
Check ((Tp-Get 'combat.hand[0].name' -State $mock) -eq 'Strike') 'Tp-Get array path'
Check ((Tp-PowerAmount -Who 0 -Name 'Downed' -Field 'BarCurrent' -State $mock) -eq 80) 'Tp-PowerAmount custom field'
Check ((Tp-PowerAmount -Who 0 -Name 'Poison' -State $mock) -eq 5) 'Tp-PowerAmount amount'
Check ((Tp-Card -Name 'Strike' -State $mock).name -eq 'Strike') 'Tp-Card by name'
Check ((Tp-Card -Index 0 -State $mock).i -eq 0) 'Tp-Card by index'
$mock2 = [pscustomobject]@{ combat = [pscustomobject]@{ enemies = @([pscustomobject]@{ name = 'Slug'; hp = 20 }) } }
Check ((Tp-Enemy -Name 'Slug' -State $mock2).hp -eq 20) 'Tp-Enemy by name'
Check ($null -eq (Tp-Card -Name 'Missing' -State $mock)) 'Tp-Card missing returns null'

$before = @{}
Add-TpLeaf $mock '' $before
$mock.combat.players[0].hp = 74
$after = @{}
Add-TpLeaf $mock '' $after
$changes = @(Compare-TpSnapshot -Before $before -After $after)
$hpChanges = @($changes | Where-Object { $_.Path -eq '.combat.players[0].hp' })
Check ($hpChanges.Count -eq 1) 'snapshot diff finds hp change'

$outDir = Join-Path (Join-Path $PSScriptRoot '..\out\_runs') 'self-test'
$t = Start-TpSuite -Name 'self-test' -OutDir $outDir
Expect-Equal -Suite $t -Name 'equal passes' -Expected 80 -Actual 80 | Out-Null
Expect-Delta -Suite $t -Name 'delta passes' -Before 80 -After 74 -Delta -6 | Out-Null
Expect-Contains -Suite $t -Name 'contains passes' -Collection @('a', 'b') -Item 'b' | Out-Null
Expect-Match -Suite $t -Name 'regex passes' -Pattern '8\d' -Actual 'hp 80' | Out-Null
Expect-PowerAmount -Suite $t -Name 'power amount passes' -Power 'Poison' -Who 0 -Expected 5 -State $mock | Out-Null
Expect-NoPower -Suite $t -Name 'no weak passes' -Power 'Weak' -Who 0 -State $mock | Out-Null
Expect-Equal -Suite $t -Name 'equal fails (expected)' -Expected 80 -Actual 74 | Out-Null
$code = Complete-TpSuite -Suite $t
Check ($code -eq 1) 'suite returns exit code 1 on failure'
Check (Test-Path (Join-Path $outDir 'summary.json')) 'summary.json written'
Check (Test-Path (Join-Path $outDir 'summary.md')) 'summary.md written'

if ($failures -eq 0) { Write-Host 'SELF-TEST: PASS'; exit 0 } else { Write-Host 'SELF-TEST: FAIL'; exit 1 }
