param(
    [ValidateSet('RelicTrade')]
    [string]$Project = 'RelicTrade',
    [switch]$Deploy,
    [switch]$Pck,
    [switch]$TestBuild
)

$ErrorActionPreference = 'Stop'

# Works both from the workspace root (Mods/scripts) and from this handoff copy
# (src/RelicTrade/scripts): walk up until the workspace tools directory exists.
$Root = $PSScriptRoot
while ($Root -and !(Test-Path (Join-Path $Root 'tools\dotnet\dotnet.exe'))) {
    $Root = Split-Path -Parent $Root
}
if (!$Root) { throw 'Could not locate the Mods workspace root.' }

# DSH runs commands under a restricted token and a read-only user profile.
# Redirect every writable location into the workspace for CLI builds.
$env:DOTNET_CLI_HOME = Join-Path $Root 'tools\dotnet-home'
$env:NUGET_PACKAGES = Join-Path $Root 'tools\nuget-packages'
$env:TEMP = Join-Path $Root 'tools\temp'
$env:TMP = Join-Path $Root 'tools\temp'
$env:APPDATA = Join-Path $Root 'tools\appdata\Roaming'
$env:LOCALAPPDATA = Join-Path $Root 'tools\appdata\Local'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $Root 'tools\nuget-http-cache'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_NOLOGO = '1'
$env:MSBUILDDISABLENODEREUSE = '1'
$env:DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER = '1'
$env:NO_PROXY = '*'
$env:HTTP_PROXY = ''
$env:HTTPS_PROXY = ''

$proj = Join-Path $Root "src\$Project\$Project.csproj"
if (!(Test-Path $proj)) { throw "Project not found: $proj" }

& (Join-Path $Root 'tools\dotnet\dotnet.exe') restore $proj --configfile (Join-Path $Root 'NuGet.Config') -v quiet
if ($LASTEXITCODE -ne 0) { throw "restore failed ($LASTEXITCODE)" }

$pckArg = if ($Pck) { 'true' } else { 'false' }
$testArg = if ($TestBuild) { 'true' } else { 'false' }
$env:DOTNET_ROLL_FORWARD = 'Major'
$env:DOTNET_ROOT = Join-Path $Root 'tools\dotnet'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
& (Join-Path $Root 'tools\dotnet\dotnet.exe') build $proj -c Debug -v minimal -m:1 `
    -p:UseSharedCompilation=false `
    -p:CopyModOnBuild=false `
    -p:RitsuLibAutoCopy=false `
    -p:RunPckExport=$pckArg `
    -p:TestBuild=$testArg `
    /nodeReuse:false
if ($LASTEXITCODE -ne 0) { throw "build failed ($LASTEXITCODE)" }

Write-Host "Built $Project -> src\$Project\.godot\mono\temp\bin\Debug\$Project.dll"

if ($Deploy) {
    & (Join-Path $PSScriptRoot 'deploy.ps1') -Projects $Project
}
