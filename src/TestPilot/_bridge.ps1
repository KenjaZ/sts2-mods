# TestPilot helper: call the sts2-mcp CLI with arguments that survive PowerShell 5.1
# native-argument quoting. Windows PowerShell strips/reshapes embedded quotes when it
# builds a native command line, so `sts2-mcp call press '{"id":"x"}'` reaches the tool as
# `{id:x}` and it fails to parse. Building the command line ourselves (CommandLineToArgvW
# rules) keeps JSON intact.
#
# Usage:
#   . 'D:\DSH Workspace\Mods\src\TestPilot\_bridge.ps1'
#   Invoke-Bridge call screen '{}' 1001
#   Invoke-Bridge call press '{"id":"..."}' 1002
#   Invoke-Bridge plan 'D:\path\steps.json' 1001

function Quote-NativeArg {
    param([string] $Value)
    if ($null -eq $Value -or $Value.Length -eq 0) { return '""' }
    if ($Value -notmatch '[\s"]') { return $Value }
    return '"' + ($Value -replace '"', '\"') + '"'
}

function Invoke-Bridge {
    param(
        [Parameter(Mandatory)][string[]] $CliArgs,
        [int] $TimeoutSec = 60
    )
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Sts2Mcp
    $psi.Arguments = (($CliArgs | ForEach-Object { Quote-NativeArg $_ }) -join ' ')
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $psi.StandardErrorEncoding = [System.Text.Encoding]::UTF8

    $proc = [System.Diagnostics.Process]::Start($psi)
    $outTask = $proc.StandardOutput.ReadToEndAsync()
    $errTask = $proc.StandardError.ReadToEndAsync()
    if (-not $proc.WaitForExit($TimeoutSec * 1000)) {
        try { $proc.Kill() } catch { }
        throw ("sts2-mcp timed out after {0}s: {1}" -f $TimeoutSec, ($CliArgs -join ' '))
    }
    $out = $outTask.Result
    $err = $errTask.Result
    if ($proc.ExitCode -ne 0) {
        throw ("sts2-mcp exit {0}: {1}`n{2}{3}" -f $proc.ExitCode, ($CliArgs -join ' '), $err, $out)
    }
    return $out
}

function Invoke-BridgeJson {
    param(
        [Parameter(Mandatory)][string] $Command,
        [hashtable] $Payload,
        [string] $Player,
        [int] $TimeoutSec = 60
    )
    $cli = @('call', $Command)
    if ($Payload -and $Payload.Count -gt 0) {
        $cli += (ConvertTo-Json -InputObject $Payload -Compress -Depth 8)
    }
    elseif ($Player) { $cli += '{}' }
    if ($Player) { $cli += $Player }

    $raw = Invoke-Bridge -CliArgs $cli -TimeoutSec $TimeoutSec
    return ($raw | ConvertFrom-Json)
}

# One-shot read: call <cmd> '{}' <player>. Returns $null for an empty reply.
function Invoke-Call {
    param(
        [Parameter(Mandatory)][string] $Command,
        [string] $Json = '{}',
        [string] $Player = '',
        [int] $TimeoutSec = 60
    )
    $cli = @('call', $Command, $Json)
    if ($Player) { $cli += $Player }
    $raw = Invoke-Bridge -CliArgs $cli -TimeoutSec $TimeoutSec
    if (-not $raw.Trim()) { return $null }
    return ($raw | ConvertFrom-Json)
}

# Preferred way to drive several steps: one JSON file, each step may carry its own
# player/timeout/optional. No PowerShell quoting is involved.
function Invoke-Plan {
    param(
        [Parameter(Mandatory)][object[]] $Steps,
        [string] $Player = '',
        [int] $TimeoutSec = 300
    )
    $path = Join-Path $env:TEMP ('tp-plan-{0}.json' -f [guid]::NewGuid().ToString('N'))
    $json = $Steps | ConvertTo-Json -Depth 8 -Compress
    [System.IO.File]::WriteAllText($path, $json, (New-Object System.Text.UTF8Encoding($false)))
    try {
        $cli = @('plan', $path)
        if ($Player) { $cli += $Player }
        return (Invoke-Bridge -CliArgs $cli -TimeoutSec $TimeoutSec)
    } finally {
        Remove-Item $path -Force -ErrorAction SilentlyContinue
    }
}
