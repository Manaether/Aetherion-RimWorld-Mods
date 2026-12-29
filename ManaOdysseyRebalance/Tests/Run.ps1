[CmdletBinding()]
param(
    [string]$RimWorldDir = $env:RW_GAME,
    [string]$Workshop = $env:RW_WS,
    [string]$HarmonyDir,
    [string]$OdysseyDir,
    [switch]$Baseline
)
$ErrorActionPreference = 'Stop'
if (!$RimWorldDir) { $RimWorldDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld' }
if (!$Workshop) { $Workshop = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100' }
if (!$HarmonyDir) { $HarmonyDir = Join-Path $Workshop '2009463077\1.7\Assemblies' }
if (!$OdysseyDir) { $OdysseyDir = Join-Path $Workshop '3846855664' }
$root = Split-Path -Parent $PSScriptRoot
$settings = @("-p:RimWorldDir=$RimWorldDir", "-p:HarmonyDir=$HarmonyDir", "-p:OdysseyDir=$OdysseyDir", '-p:UseSharedCompilation=false')

foreach ($project in 'Source\ManaOdysseyRebalance.csproj','Tests\MasteryTests.csproj','Tests\Probe\Probe.csproj') {
    dotnet build (Join-Path $root $project) --nologo -c Release @settings
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $project" }
}
$runner = Join-Path $PSScriptRoot 'bin\Release\Aetherion.MasteryTests.dll'
$paths = @($RimWorldDir,$HarmonyDir,$OdysseyDir)
if (!$Baseline) { $paths += (Join-Path $root 'Assemblies\Aetherion.ManaOdysseyRebalance.dll') }
dotnet $runner @paths
if ($LASTEXITCODE -ne 0) { throw 'Mastery checks failed.' }
