param(
    [string]$Project = "D:\DSH Workspace\Mods\src\RelicTrade",
    [string]$Pck = "D:\DSH Workspace\Mods\dist\RelicTrade.pck"
)

$ErrorActionPreference = "Stop"
$forbidden = @("settings_ui.json", "rest_site_ui.json")
$failed = $false

$loc = Join-Path $Project "localization"
if (-not (Test-Path $loc)) {
    throw "Localization folder not found: $loc"
}

foreach ($file in Get-ChildItem $loc -Recurse -File) {
    if ($forbidden -contains $file.Name) {
        Write-Error "Forbidden localization table in project: $($file.FullName)"
        $failed = $true
    }
}

$trade = Get-ChildItem $loc -Recurse -File -Filter "trade_ui.json"
if ($trade.Count -lt 2) {
    Write-Error "Expected zhs/eng trade_ui.json; found $($trade.Count)"
    $failed = $true
}

if (Test-Path $Pck) {
    $bytes = [System.IO.File]::ReadAllBytes($Pck)
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    foreach ($name in $forbidden) {
        if ($text.Contains("localization/zhs/$name") -or $text.Contains("localization/eng/$name")) {
            Write-Error "Forbidden localization table inside pck: $name"
            $failed = $true
        }
    }
    if (-not $text.Contains("localization/zhs/trade_ui.json")) {
        Write-Error "trade_ui.json missing from pck."
        $failed = $true
    }
} else {
    Write-Warning "PCK not found, skipped pck check: $Pck"
}

if ($failed) { exit 1 }
Write-Host "Localization table layout OK: only trade_ui.json is shipped."
