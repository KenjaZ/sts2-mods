param([int]$Tail = 120)

$Game = 'D:\Game\Steam\steamapps\common\Slay the Spire 2'
$candidates = @(
    (Join-Path $Game 'logs\godot.log'),
    (Join-Path $Game 'logs\game.log'),
    (Join-Path $env:APPDATA 'SlayTheSpire2\logs\godot.log')
) | Where-Object { Test-Path $_ }

if (-not $candidates) {
    Write-Host "No log file found. Launch with scripts\launch-debug.ps1 (adds --log) first."
    Get-ChildItem (Join-Path $Game 'logs') -ErrorAction SilentlyContinue | Select-Object Name, Length, LastWriteTime
    exit 1
}

$log = $candidates | Sort-Object { (Get-Item $_).LastWriteTime } -Descending | Select-Object -First 1
Write-Host "=== $log ==="
Get-Content $log -Tail $Tail
