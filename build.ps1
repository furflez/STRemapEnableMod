<#
.SYNOPSIS
  Builds STRemapEnableMod and packages the release zips in .\dist.

.PARAMETER GameDir
  Stage Tour folder with BepInEx 6 IL2CPP installed and launched once
  (the build needs the generated BepInEx\interop assemblies).
  Defaults to the STAGETOUR_DIR environment variable.

.PARAMETER Install
  Also copies the built DLL into <GameDir>\BepInEx\plugins.

.EXAMPLE
  .\build.ps1 -GameDir "C:\Games\Stage Tour"
#>
param(
    [string]$GameDir = $env:STAGETOUR_DIR,
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'src\STRemapEnableMod.csproj'

# Build-time pin: the BepInEx build this release was tested with.
$bepinexBuild = '793'
$bepinexZip   = 'BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip'
$bepinexUrl   = "https://builds.bepinex.dev/projects/bepinex_be/$bepinexBuild/$bepinexZip"

if (-not $GameDir) { throw 'Pass -GameDir or set STAGETOUR_DIR to the Stage Tour folder.' }

[xml]$csproj = Get-Content $project
$version = $csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

dotnet build $project -c Release -nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$dll  = Join-Path $root 'src\bin\Release\net6.0\STRemapEnableMod.dll'
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'stage'
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue

# 1) Plugin only: extract over a game that already has BepInEx 6 IL2CPP.
$pluginDir = Join-Path $stage 'plugin\BepInEx\plugins\STRemapEnableMod'
New-Item -ItemType Directory -Force $pluginDir | Out-Null
Copy-Item $dll $pluginDir
Copy-Item (Join-Path $root 'README.md') (Join-Path $stage 'plugin\STRemapEnableMod-README.md')
$pluginZip = Join-Path $dist "STRemapEnableMod-v$version.zip"
Remove-Item $pluginZip -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage 'plugin\*') -DestinationPath $pluginZip

# 2) Full pack: BepInEx + plugin, extract straight into the game folder.
$cache = Join-Path $dist "bepinex-be.$bepinexBuild.zip"
if (-not (Test-Path $cache)) {
    Write-Host "Downloading BepInEx build $bepinexBuild..."
    Invoke-WebRequest $bepinexUrl -OutFile $cache
}
$full = Join-Path $stage 'full'
Expand-Archive $cache -DestinationPath $full
Copy-Item (Join-Path $stage 'plugin\*') $full -Recurse -Force
$fullZip = Join-Path $dist "STRemapEnableMod-v$version-with-BepInEx.zip"
Remove-Item $fullZip -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $full '*') -DestinationPath $fullZip  # '*' includes .doorstop_version on Windows

Remove-Item $stage -Recurse -Force
Write-Host "`nPackages:"
Get-ChildItem $dist -Filter 'STRemapEnableMod-*.zip' | ForEach-Object { Write-Host "  $($_.FullName)" }

if ($Install) {
    $target = Join-Path $GameDir 'BepInEx\plugins\STRemapEnableMod'
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item $dll $target -Force
    Write-Host "Installed to $target"
}
