# Builds 1.7/Assemblies/TraumaOfTheRim.dll without the .NET 10 SDK: the Roslyn compiler
# of an installed SDK (8 or later) compiles against the game's own .NET 10 class library.
# With the .NET 10 SDK installed, `dotnet build Source/TraumaOfTheRim.csproj -c Release`
# does the same job.
param(
    [string]$RimWorldDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$HarmonyDir = ''
)
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
if ($HarmonyDir -eq '') {
    $HarmonyDir = Join-Path $RimWorldDir '..\..\workshop\content\294100\2009463077\1.7\Assemblies'
}
foreach ($required in @((Join-Path $RimWorldDir 'Assembly-CSharp.dll'), (Join-Path $RimWorldDir 'Waylith.dll'), (Join-Path $HarmonyDir '0Harmony.dll'))) {
    if (-not (Test-Path $required)) { throw "Missing reference: $required" }
}

$sdkLine = dotnet --list-sdks | Select-Object -Last 1
if ($sdkLine -notmatch '^(\S+) \[(.+)\]$') { throw 'No .NET SDK found.' }
$csc = Join-Path (Join-Path $Matches[2] $Matches[1]) 'Roslyn\bincore\csc.dll'
if (-not (Test-Path $csc)) { throw "Compiler not found: $csc" }

# The game's managed .NET library (native DLLs of the folder are not references).
$refs = Get-ChildItem $RimWorldDir -File | Where-Object {
    $_.Name -match '^(System(\..+)?|netstandard|mscorlib|Microsoft\.CSharp|Microsoft\.Win32\..+|WindowsBase)\.dll$' -and
    $_.Name -notmatch '\.Native\.dll$'
} | ForEach-Object { $_.FullName }
$refs += 'Assembly-CSharp.dll', 'UnityStubs.dll', 'Waylith.dll' | ForEach-Object { Join-Path $RimWorldDir $_ }
$refs += Join-Path $HarmonyDir '0Harmony.dll'

$sources = Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter *.cs |
    Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } | ForEach-Object { $_.FullName }

$outDir = Join-Path $root '1.7\Assemblies'
New-Item -ItemType Directory -Force $outDir | Out-Null
$rsp = Join-Path $root 'Build\obj\build-1.7.rsp'
New-Item -ItemType Directory -Force (Split-Path -Parent $rsp) | Out-Null
$lines = @($refs | ForEach-Object { "-r:`"$_`"" }) + @($sources | ForEach-Object { "`"$_`"" })
Set-Content -Path $rsp -Value $lines -Encoding utf8

dotnet $csc -nologo -nostdlib -target:library -optimize+ -deterministic -debug:embedded `
    -langversion:12 -nullable:disable "-out:$(Join-Path $outDir 'TraumaOfTheRim.dll')" "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "Build failed (csc exit code $LASTEXITCODE)." }
Write-Output "Built $(Join-Path $outDir 'TraumaOfTheRim.dll') with $csc against $RimWorldDir"
