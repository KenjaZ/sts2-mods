# TestPilot assertion library — Phase 1
# Dot-source from a test script:
#   . 'D:\DSH Workspace\Mods\src\TestPilot\assert\TestPilotAssert.ps1'
#   $t = Start-TpSuite -Name 'TeamRevive-F1' -OutDir '...\out\TeamRevive\2026-12-13-f1'
#   Expect-Equal -Suite $t -Name 'bar' -Expected 75 -Actual 75
#   Complete-TpSuite -Suite $t -Exit
#
# No dependencies beyond the TestPilot CLI (sts2-mcp.exe) and PowerShell.

$script:TpRoot = Split-Path -Parent $PSScriptRoot
$script:TpCli = Join-Path $script:TpRoot 'tool\sts2-mcp\sts2-mcp.exe'
$script:TpPlayer = $null
$script:TpSummaryJson = 'summary.json'
$script:TpSummaryMd = 'summary.md'

# ---- CLI plumbing -----------------------------------------------------------

function Set-TpCli {
    param([string] $Path, [string] $Player)
    if ($Path) { $script:TpCli = $Path }
    $script:TpPlayer = $Player
}

# Windows PowerShell strips quotes when building native command lines; escape them the way sts2-mcp expects.
function ConvertTo-TpArg([string] $Json) {
    if ([string]::IsNullOrWhiteSpace($Json)) { return '{}' }
    return $Json.Replace('"', '\"')
}

function Invoke-Tp {
    param(
        [Parameter(Mandatory)][string] $Command,
        [string] $Json = '{}',
        [string] $Player
    )
    $p = if ($Player) { $Player } elseif ($script:TpPlayer) { $script:TpPlayer } else { $null }
    $cliArgs = @('call', $Command, (ConvertTo-TpArg $Json))
    if ($p) { $cliArgs += $p }
    $raw = & $script:TpCli @cliArgs 2>&1 | Out-String
    try { return ($raw | ConvertFrom-Json) }
    catch { throw ("sts2-mcp '$Command' failed: " + $raw.Trim()) }
}

function Tp-State {
    param([string] $Detail = 'summary', [string] $Player)
    return Invoke-Tp -Command 'state' -Json ('{"detail":"' + $Detail + '"}') -Player $Player
}

# ---- State access -----------------------------------------------------------

# Read a dotted path, with optional numeric indexes: combat.side, players[0].hp, combat.hand[1].name
function Tp-Get {
    param(
        [Parameter(Mandatory)][string] $Path,
        $State
    )
    if ($null -eq $State) { $State = Tp-State }
    $cur = $State
    foreach ($token in ($Path -split '\.')) {
        if ($token -match '^([^\[\]]+)(\[(\d+)\])?$') {
            $name = $Matches[1]
            $index = $Matches[3]
            if ($null -eq $cur) { return $null }
            $cur = $cur.$name
            if ($index -ne '') {
                if ($null -eq $cur) { return $null }
                $arr = @($cur)
                if ([int]$index -ge $arr.Count) { return $null }
                $cur = $arr[[int]$index]
            }
        }
        else { return $null }
    }
    return $cur
}

# First power whose name contains -Name (e.g. 'DownedPower', '中毒', 'Deaths').
function Tp-Power {
    param(
        [int] $Who = 0,
        [Parameter(Mandatory)][string] $Name,
        $State
    )
    if ($null -eq $State) { $State = Tp-State }
    $powers = @($State.combat.players[$Who].powers)
    return ($powers | Where-Object { $_.name -and $_.name -like "*$Name*" } | Select-Object -First 1)
}

# Read a numeric field from a power: Tp-PowerAmount -Who 1 -Name 'DownedPower' -Field 'BarCurrent'
function Tp-PowerAmount {
    param(
        [int] $Who = 0,
        [Parameter(Mandatory)][string] $Name,
        [string] $Field = 'amount',
        $State
    )
    $p = Tp-Power -Who $Who -Name $Name -State $State
    if ($null -eq $p) { return $null }
    return $p.$Field
}

function Tp-Player {
    param([int] $Index = 0, $State)
    if ($null -eq $State) { $State = Tp-State }
    return $State.players[$Index]
}

# ---- Game-specific helpers (P2) ---------------------------------------------

# Find a hand card by index or by name/id (substring unless -Exact).
function Tp-Card {
    param(
        [string] $Name,
        [int] $Index = -1,
        [switch] $Exact,
        $State
    )
    if ($null -eq $State) { $State = Tp-State }
    $hand = @($State.combat.hand)
    if ($Index -ge 0) {
        if ($Index -ge $hand.Count) { return $null }
        return $hand[$Index]
    }
    if (-not $Name) { return $null }
    foreach ($card in $hand) {
        if ($card.id -and $card.id -eq $Name) { return $card }
        if ($Exact -and $card.name -eq $Name) { return $card }
        if (-not $Exact -and $card.name -and $card.name -like "*$Name*") { return $card }
    }
    return $null
}

function Tp-Hand {
    param($State)
    if ($null -eq $State) { $State = Tp-State }
    return @($State.combat.hand)
}

# Find an enemy by index or by name (substring).
function Tp-Enemy {
    param(
        [string] $Name,
        [int] $Index = -1,
        $State
    )
    if ($null -eq $State) { $State = Tp-State }
    $enemies = @($State.combat.enemies)
    if ($Index -ge 0) {
        if ($Index -ge $enemies.Count) { return $null }
        return $enemies[$Index]
    }
    if (-not $Name) { return $null }
    return ($enemies | Where-Object { $_.name -and $_.name -like "*$Name*" } | Select-Object -First 1)
}

# What the card face shows while aiming (rendered text), via aim_card.
function Tp-RenderedText {
    param(
        [Parameter(Mandatory)][int] $HandIndex,
        [int] $Target = -1,
        [int] $Ally = -1,
        [string] $Player
    )
    $json = '{"handIndex":' + $HandIndex
    if ($Target -ge 0) { $json += ',"target":' + $Target }
    if ($Ally -ge 0) { $json += ',"ally":' + $Ally }
    $json += '}'
    return Invoke-Tp -Command 'aim_card' -Json $json -Player $Player
}

# Numeric preview while aiming (model layer), via preview_card.
function Tp-Preview {
    param(
        [Parameter(Mandatory)][int] $HandIndex,
        [int] $Target = -1,
        [int] $Ally = -1,
        [string] $Mode = 'normal',
        [string] $Player
    )
    $json = '{"handIndex":' + $HandIndex + ',"mode":"' + $Mode + '"'
    if ($Target -ge 0) { $json += ',"target":' + $Target }
    if ($Ally -ge 0) { $json += ',"ally":' + $Ally }
    $json += '}'
    return Invoke-Tp -Command 'preview_card' -Json $json -Player $Player
}

# ---- Snapshots / diff -------------------------------------------------------

function Add-TpLeaf {
    param($Value, [string] $Path, [hashtable] $Out)
    if ($null -eq $Value) { $Out[$Path] = $null; return }
    if ($Value -is [string] -or $Value -is [ValueType]) { $Out[$Path] = $Value; return }
    if ($Value -is [System.Collections.IDictionary]) {
        foreach ($key in $Value.Keys) { Add-TpLeaf $Value[$key] ("$Path.$key") $Out }
        return
    }
    if ($Value -is [System.Collections.IEnumerable]) {
        $i = 0
        foreach ($item in $Value) { Add-TpLeaf $item ("$Path[$i]") $Out; $i++ }
        return
    }
    foreach ($prop in $Value.PSObject.Properties) { Add-TpLeaf $prop.Value ("$Path.$($prop.Name)") $Out }
}

# Flattened state; compare two snapshots to see exactly what changed.
function New-TpSnapshot {
    param([string] $Detail = 'full', [string] $Player)
    $state = Tp-State -Detail $Detail -Player $Player
    $leaves = @{}
    Add-TpLeaf $state '' $leaves
    return $leaves
}

function Compare-TpSnapshot {
    param(
        [hashtable] $Before,
        [hashtable] $After,
        [string[]] $Ignore = @()
    )
    $keys = @($Before.Keys) + @($After.Keys) | Sort-Object -Unique
    $changes = New-Object System.Collections.ArrayList
    foreach ($key in $keys) {
        $ignored = $false
        foreach ($pattern in $Ignore) { if ($key -like $pattern) { $ignored = $true; break } }
        if ($ignored) { continue }
        $b = $Before[$key]
        $a = $After[$key]
        if (-not (Test-TpEqual $b $a)) {
            $changes.Add([pscustomobject]@{ Path = $key; Before = $b; After = $a }) | Out-Null
        }
    }
    return $changes
}

# ---- Suite / expectations ---------------------------------------------------

function Start-TpSuite {
    param(
        [Parameter(Mandatory)][string] $Name,
        [string] $OutDir
    )
    if (-not $OutDir) {
        $OutDir = Join-Path (Join-Path (Join-Path $script:TpRoot 'out') '_runs') ((Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + ($Name -replace '[^\w\-]', '_'))
    }
    New-Item -ItemType Directory -Force $OutDir | Out-Null
    return [pscustomobject]@{
        Name    = $Name
        OutDir  = (Resolve-Path $OutDir).Path
        Started = Get-Date
        Results = (New-Object System.Collections.ArrayList)
    }
}

function Test-TpEqual($A, $B) {
    if ($A -eq $B) { return $true }
    try { return ([decimal]$A -eq [decimal]$B) } catch { return $false }
}

function Add-TpResult {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][bool] $Ok,
        [Parameter(Mandatory)][string] $Name,
        [string] $Detail = ''
    )
    $Suite.Results.Add([pscustomobject]@{ Ok = $Ok; Name = $Name; Detail = $Detail }) | Out-Null
    if ($Ok) {
        Write-Host ("[assert] PASS  " + $Name)
    } else {
        Write-Host ("[assert] FAIL  " + $Name) -ForegroundColor Red
        if ($Detail) { Write-Host ("         " + $Detail) -ForegroundColor DarkYellow }
    }
    return $Ok
}

function Expect-True {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][bool] $Condition,
        [string] $Detail = ''
    )
    if (-not $Condition -and -not $Detail) { $Detail = 'condition is false' }
    return Add-TpResult -Suite $Suite -Ok $Condition -Name $Name -Detail $Detail
}

function Expect-Equal {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        $Expected,
        $Actual
    )
    $ok = Test-TpEqual $Expected $Actual
    $detail = if ($ok) { '' } else { "expected '$Expected', got '$Actual'" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

function Expect-Contains {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        $Collection,
        $Item
    )
    $ok = $false
    foreach ($x in @($Collection)) { if (Test-TpEqual $x $Item) { $ok = $true; break } }
    $detail = if ($ok) { '' } else { "collection does not contain '$Item'" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

# Expects Actual - Expected to equal Delta (tolerance for rounding).
function Expect-Delta {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][decimal] $Before,
        [Parameter(Mandatory)][decimal] $After,
        [Parameter(Mandatory)][decimal] $Delta,
        [decimal] $Tolerance = 0
    )
    $actual = $After - $Before
    $ok = ([math]::Abs($actual - $Delta) -le $Tolerance)
    $detail = if ($ok) { '' } else { "delta expected $Delta, got $actual (before $Before, after $After)" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

# Regex match on a string (e.g. rendered card text).
function Expect-Match {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][string] $Pattern,
        $Actual
    )
    $ok = (([string]$Actual) -match $Pattern)
    $detail = if ($ok) { '' } else { "'$Actual' does not match /$Pattern/" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

# Power field expectation: player <Who> (players first), power name contains <Power>.
function Expect-PowerAmount {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][string] $Power,
        [int] $Who = 0,
        [string] $Field = 'amount',
        $Expected,
        [decimal] $Tolerance = 0,
        $State
    )
    $actual = Tp-PowerAmount -Who $Who -Name $Power -Field $Field -State $State
    if ($null -eq $actual) {
        return Add-TpResult -Suite $Suite -Ok $false -Name $Name -Detail ("power '$Power' not found on player $Who")
    }
    $ok = ([math]::Abs([decimal]$actual - [decimal]$Expected) -le $Tolerance)
    $detail = if ($ok) { '' } else { "expected $Power.$Field = $Expected, got $actual" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

function Expect-NoPower {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][string] $Power,
        [int] $Who = 0,
        $State
    )
    $p = Tp-Power -Who $Who -Name $Power -State $State
    $ok = ($null -eq $p)
    $detail = if ($ok) { '' } else { "unexpected power '$($p.name)' x$($p.amount) on player $Who" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

function Expect-RenderedContains {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)] $Rendered,
        [Parameter(Mandatory)][string] $Text
    )
    $joined = (@($Rendered.texts) -join ' ')
    $ok = $joined.Contains($Text)
    $detail = if ($ok) { '' } else { "rendered text [$joined] does not contain '$Text'" }
    return Add-TpResult -Suite $Suite -Ok $ok -Name $Name -Detail $detail
}

# Poll a condition until true; replaces ad-hoc Start-Sleep for turns/sync.
function Wait-TpUntil {
    param(
        [Parameter(Mandatory)] $Suite,
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][scriptblock] $Condition,
        [int] $Timeout = 15,
        [int] $IntervalMs = 250
    )
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $Timeout) {
        try { if (& $Condition) { return Add-TpResult -Suite $Suite -Ok $true -Name $Name -Detail ("within {0:N1}s" -f $sw.Elapsed.TotalSeconds) } } catch { }
        Start-Sleep -Milliseconds $IntervalMs
    }
    return Add-TpResult -Suite $Suite -Ok $false -Name $Name -Detail ("timeout after ${Timeout}s")
}

# ---- Report -----------------------------------------------------------------

function Complete-TpSuite {
    param(
        [Parameter(Mandatory)] $Suite,
        [switch] $Exit
    )
    $results = @($Suite.Results)
    $failed = @($results | Where-Object { -not $_.Ok }).Count
    $passed = $results.Count - $failed
    $summary = [pscustomobject]@{
        name     = $Suite.Name
        started  = $Suite.Started.ToString('o')
        finished = (Get-Date).ToString('o')
        total    = $results.Count
        passed   = $passed
        failed   = $failed
        results  = $results
    }
    $summary | ConvertTo-Json -Depth 6 | Set-Content -Path (Join-Path $Suite.OutDir $script:TpSummaryJson) -Encoding UTF8

    $md = New-Object System.Text.StringBuilder
    [void]$md.AppendLine('# ' + $Suite.Name)
    [void]$md.AppendLine('')
    [void]$md.AppendLine(("结果：**{0} passed / {1} failed / {2} total**" -f $passed, $failed, $results.Count))
    [void]$md.AppendLine('')
    [void]$md.AppendLine('| 结果 | 断言 | 说明 |')
    [void]$md.AppendLine('|---|---|---|')
    foreach ($r in $results) {
        $mark = if ($r.Ok) { 'PASS' } else { 'FAIL' }
        $detail = ('' + $r.Detail) -replace '\|', '\|'
        [void]$md.AppendLine(("| {0} | {1} | {2} |" -f $mark, $r.Name, $detail))
    }
    Set-Content -Path (Join-Path $Suite.OutDir $script:TpSummaryMd) -Value $md.ToString() -Encoding UTF8

    Write-Host ''
    if ($failed -eq 0) {
        Write-Host ("[assert] RESULT: PASS ({0}/{0})" -f $results.Count) -ForegroundColor Green
    } else {
        Write-Host ("[assert] RESULT: FAIL ({0}/{1})" -f $failed, $results.Count) -ForegroundColor Red
    }
    Write-Host ("[assert] report: " + $Suite.OutDir)
    $code = if ($failed -gt 0) { 1 } else { 0 }
    if ($Exit) { exit $code }
    return $code
}
