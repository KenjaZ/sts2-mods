param(
    [string[]]$Projects = @('RelicTrade'),
    [switch]$SkipRitsuLib
)

$ErrorActionPreference = 'Stop'

# Works both from Mods/scripts and src/RelicTrade/scripts.
$Root = $PSScriptRoot
while ($Root -and !(Test-Path (Join-Path $Root 'tools\dotnet\dotnet.exe'))) {
    $Root = Split-Path -Parent $Root
}
if (!$Root) { throw 'Could not locate the Mods workspace root.' }
$Game = 'D:\Game\Steam\steamapps\common\Slay the Spire 2'
$Mods = Join-Path $Game 'Mods'

foreach ($p in $Projects) {
    $bin = Join-Path $Root "src\$p\.godot\mono\temp\bin\Debug"
    $dll = Join-Path $bin "$p.dll"
    $man = Join-Path $Root "src\$p\$p.json"
    if (!(Test-Path $dll)) { throw "Missing build output: $dll (run scripts\build.ps1 -Project $p first)" }
    if (!(Test-Path $man)) { throw "Missing manifest: $man" }

    $dst = Join-Path $Mods $p
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    Copy-Item $dll (Join-Path $dst "$p.dll") -Force
    Copy-Item $man (Join-Path $dst "$p.json") -Force
    $pdb = Join-Path $bin "$p.pdb"
    if (Test-Path $pdb) { Copy-Item $pdb (Join-Path $dst "$p.pdb") -Force }
    Write-Host "Deployed $p -> $dst"
}

if (-not $SkipRitsuLib) {
    $nupkg = Join-Path $Root 'tools\ritsulib-nupkg'
    $compatFile = Join-Path $nupkg 'contentFiles\any\any\compat-target.txt'
    if (!(Test-Path $compatFile)) { throw "RitsuLib package not unpacked at $nupkg" }

    $compat = (Get-Content $compatFile -Raw).Trim()
    $rdst = Join-Path $Mods 'STS2-RitsuLib'
    New-Item -ItemType Directory -Force -Path (Join-Path $rdst 'shared'), (Join-Path $rdst "compat\$compat"), (Join-Path $rdst 'viewer') | Out-Null

    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.Shared.*') (Join-Path $rdst 'shared') -Force
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.Ui.*') (Join-Path $rdst 'shared') -Force
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.Settings.*') (Join-Path $rdst 'shared') -Force

    $variant = Join-Path $rdst "compat\$compat"
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.dll') $variant -Force
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.xml') $variant -Force
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.Runtime.*') $variant -Force
    Copy-Item (Join-Path $nupkg 'lib\net9.0\STS2-RitsuLib.pdb') $variant -Force -ErrorAction SilentlyContinue
    Copy-Item $compatFile $variant -Force

    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\viewer\*') (Join-Path $rdst 'viewer') -Recurse -Force
    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\loader\STS2-RitsuLib.dll') $rdst -Force
    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\mod_manifest.json') $rdst -Force
    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\ritsulib-variants.manifest') $rdst -Force
    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\RitsuLib.References.props') $rdst -Force
    Copy-Item (Join-Path $nupkg 'contentFiles\any\any\assets.rpak') $rdst -Force
    Write-Host "Deployed RitsuLib runtime (compat $compat) -> $rdst"
}
