# Copies only what the game loads into a clean folder, ready for the Workshop uploader.
# Usage: powershell -File Build/make-release.ps1 [-Out <folder>]   (default: ../_release/TraumaOfTheRim)
param([string]$Out = '')
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
if ($Out -eq '') { $Out = Join-Path (Split-Path -Parent $root) '_release\TraumaOfTheRim' }
$Out = [IO.Path]::GetFullPath($Out)
if ($Out.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { throw 'The release folder must be outside the repository.' }

foreach ($version in '1.6', '1.7') {
    if (-not (Test-Path (Join-Path $root "$version\Assemblies\TraumaOfTheRim.dll"))) { throw "Missing $version DLL: build first." }
}

if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Path $Out | Out-Null

foreach ($item in 'About', 'Defs', 'Patches', 'Languages', 'Textures', '1.6', '1.7', 'LoadFolders.xml', 'LICENSE') {
    $src = Join-Path $root $item
    if (Test-Path $src) { Copy-Item $src -Destination $Out -Recurse }
}
Write-Output "Release folder: $Out"
