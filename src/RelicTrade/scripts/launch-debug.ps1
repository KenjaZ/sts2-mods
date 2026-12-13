param(
    [string]$ExtraArgs = '',
    [switch]$Wait
)

$ErrorActionPreference = 'Stop'
$Game = 'D:\Game\Steam\steamapps\common\Slay the Spire 2'
$exe = Join-Path $Game 'SlayTheSpire2.exe'
if (!(Test-Path $exe)) { throw "Game not found: $exe" }

$launchArgs = @('--log', '--windowed', '--resolution', '1280x720')
if ($ExtraArgs) { $launchArgs += $ExtraArgs.Split(' ', [System.StringSplitOptions]::RemoveEmptyEntries) }

Write-Host "Launching: $exe $($launchArgs -join ' ')"
$p = Start-Process -FilePath $exe -ArgumentList $launchArgs -WorkingDirectory $Game -PassThru
if ($Wait) { $p.WaitForExit() } else { Write-Host "PID=$($p.Id)" }
