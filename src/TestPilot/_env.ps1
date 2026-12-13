# TestPilot environment — dot-source this at the start of every test-pilot command.
#   Set-ExecutionPolicy -Scope Process Bypass -Force
#   . 'D:\DSH Workspace\Mods\src\TestPilot\_env.ps1'

$env:DOTNET_ROOT = 'D:\DSH Workspace\Mods\tools\dotnet'
$env:PATH = "$env:DOTNET_ROOT;D:\DSH Workspace\Mods\tools\ilspy;$env:PATH"
# ilspycmd 9.1 targets net8; let it run on the workspace .NET 9 runtime.
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:STS2_GAME_DIR = 'D:\Game\Steam\steamapps\common\Slay the Spire 2'
# Note: do NOT set STS2_DATA_DIR — sts2-mcp uses it for the user data dir
# (%APPDATA%\SlayTheSpire2: bridge instances, profiles), not the game's data folder.
$env:STS2_DATA = "$env:STS2_GAME_DIR\data_sts2_windows_x86_64"
$env:STS2_MCP_CACHE = 'D:\DSH Workspace\Mods\src\TestPilot\cache'
$env:DOTNET_CLI_HOME = 'D:\DSH Workspace\Mods\tools\dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:TMP = 'D:\DSH Workspace\Mods\tools\temp'
$env:TEMP = $env:TMP
# The machine has a dead system proxy at 127.0.0.1:7990; bypass it for CLI tools.
$env:NO_PROXY = '*'
$env:HTTP_PROXY = ''
$env:HTTPS_PROXY = ''

$script:Sts2Mcp = 'D:\DSH Workspace\Mods\src\TestPilot\tool\sts2-mcp\sts2-mcp.exe'
$script:TestPilotRoot = 'D:\DSH Workspace\Mods\src\TestPilot'
$script:GameDir = $env:STS2_GAME_DIR
$script:GameExe = Join-Path $script:GameDir 'SlayTheSpire2.exe'

function Invoke-Sts2 {
    param(
        [Parameter(Mandatory)] [string] $Command,
        [string] $Json,
        [string] $Player,
        [string[]] $Extra
    )
    $argList = @($Command)
    if ($Json) { $argList += $Json }
    if ($Player) { $argList += $Player }
    if ($Extra) { $argList += $Extra }
    & $script:Sts2Mcp @argList
}

# Starts one offline test copy of the game.
#   Start-TestCopy -ClientId 1001 -Role host
#   Start-TestCopy -ClientId 1002 -Role join
function Start-TestCopy {
    param(
        [Parameter(Mandatory)] [int] $ClientId,
        [ValidateSet('host', 'join', '')] [string] $Role = '',
        [switch] $Windowed
    )
    $args = @(
        '--force-steam=off',
        "--clientId=$ClientId",
        '--windowed',
        '--resolution', '1280x720'
    )
    if ($Role) { $args += "--fastmp=$Role" }
    Install-Bridge
    Start-Process -FilePath $script:GameExe -ArgumentList $args -WorkingDirectory $script:GameDir
}

function Stop-TestCopies {
    Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 800
    Remove-Bridge
}

# Enables or disables a mod through the game's own mod settings
# (settings.save -> mod_settings.mod_list), the same state the in-game
# Settings > Modding toggles write. No folder moves needed.
#
# Run with that profile's game copy CLOSED: the game overwrites settings.save
# on exit, so a write while it is running can be lost.
function Set-ModEnabled {
    param(
        [string[]] $ModId,
        [bool] $Enabled,
        [int[]] $ClientIds = @(1001, 1002, 1003, 1004)
    )
    foreach ($clientId in $ClientIds) {
        $path = Join-Path $env:APPDATA "SlayTheSpire2\default\$clientId\settings.save"
        if (-not (Test-Path $path)) { continue }
        $settings = Get-Content $path -Raw | ConvertFrom-Json
        if ($null -eq $settings.mod_settings) {
            $settings | Add-Member -NotePropertyName mod_settings -NotePropertyValue ([pscustomobject]@{ mods_enabled = $true })
        }
        if ($null -eq $settings.mod_settings.mod_list) {
            $settings.mod_settings | Add-Member -NotePropertyName mod_list -NotePropertyValue @()
        }
        foreach ($id in $ModId) {
            $entry = $settings.mod_settings.mod_list | Where-Object { $_.id -eq $id } | Select-Object -First 1
            if ($entry) {
                $entry.is_enabled = $Enabled
            } else {
                $settings.mod_settings.mod_list += [pscustomobject]@{
                    id         = $id
                    is_enabled = $Enabled
                    source     = 'mods_directory'
                }
            }
        }
        $settings | ConvertTo-Json -Depth 12 | Set-Content -Path $path -Encoding UTF8
        Write-Host ("profile ${clientId}: " + (($ModId | ForEach-Object { "$_=$Enabled" }) -join ', '))
    }
}

function Get-ModEnabled {
    param([int] $ClientId = 1001)
    $path = Join-Path $env:APPDATA "SlayTheSpire2\default\$ClientId\settings.save"
    (Get-Content $path -Raw | ConvertFrom-Json).mod_settings.mod_list |
        Where-Object { $_.id } |
        Select-Object id, is_enabled
}

# ---- Bridge lifecycle -------------------------------------------------------
# TestPilot (the bridge mod) is a local test tool, not a permanent game mod:
# it is copied into <game>\Mods\Sts2Bridge only while a test copy is running and
# removed on Stop-TestCopies, so normal play never lists/loads it.

function Get-BridgeOutDir {
    $dirs = Get-ChildItem "$script:TestPilotRoot\cache\bridge" -Directory -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending
    foreach ($d in $dirs) {
        $out = Join-Path $d.FullName 'out'
        if (Test-Path $out) { return $out }
    }
    return $null
}

function Install-Bridge {
    $out = Get-BridgeOutDir
    if (-not $out) { Write-Host 'no bridge build yet; run: sts2-mcp setup'; return }
    # A second client launched while the first is running must not re-copy over a locked DLL.
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
        Write-Host 'bridge install skipped: a game copy is already running (bridge already in place)'
        return
    }
    $dst = Join-Path $script:GameDir 'Mods\Sts2Bridge'
    try {
        Remove-Item $dst -Recurse -Force -ErrorAction SilentlyContinue
        New-Item -ItemType Directory -Force $dst | Out-Null
        Copy-Item (Join-Path $out '*') $dst -Recurse -Force
    } catch {
        Write-Host ('bridge install failed: ' + $_.Exception.Message + ' (bridge may be in use)')
        return
    }
    Set-ModEnabled -ModId @('Sts2Bridge') -Enabled $true | Out-Null
    Write-Host "bridge installed (test only): $dst"
}

function Remove-Bridge {
    if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
        Write-Host 'bridge remove skipped: game is still running'
        return
    }
    $dst = Join-Path $script:GameDir 'Mods\Sts2Bridge'
    if (Test-Path $dst) {
        Remove-Item $dst -Recurse -Force
        Write-Host 'bridge removed from game mods'
    }
}
