<#
.SYNOPSIS
  Builds STRemapEnableMod and packages the release zip in .\dist.
  The zip bundles BepInEx: users only extract it into the game folder.

.PARAMETER GameDir
  Stage Tour folder with BepInEx 6 IL2CPP installed and launched once
  (the build needs the generated BepInEx\interop assemblies).
  Defaults to the STAGETOUR_DIR environment variable.

.PARAMETER Install
  Also copies the built DLL into <GameDir>\BepInEx\plugins\STRemapEnableMod.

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

# The BepInEx build this release is tested with.
$bepinexBuild = '793'
$bepinexUrl   = "https://builds.bepinex.dev/projects/bepinex_be/$bepinexBuild/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip"
$bepinexLicenseUrl = 'https://raw.githubusercontent.com/BepInEx/BepInEx/master/LICENSE'

if (-not $GameDir) { throw 'Pass -GameDir or set STAGETOUR_DIR to the Stage Tour folder.' }

[xml]$csproj = Get-Content $project
$version = $csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

dotnet build $project -c Release -nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$dll = Join-Path $root 'src\bin\Release\net6.0\STRemapEnableMod.dll'

# Downloads are cached in dist\ (ignored by git).
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$bepinexZip = Join-Path $dist "bepinex-be.$bepinexBuild.zip"
if (-not (Test-Path $bepinexZip)) {
    Write-Host "Downloading BepInEx build $bepinexBuild..."
    Invoke-WebRequest $bepinexUrl -OutFile $bepinexZip
}
$bepinexLicense = Join-Path $dist 'LICENSE-BepInEx.txt'
if (-not (Test-Path $bepinexLicense)) { Invoke-WebRequest $bepinexLicenseUrl -OutFile $bepinexLicense }

# Layout = game folder: extract the zip next to StageTour.exe.
$stage = Join-Path $dist 'stage'
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
Expand-Archive $bepinexZip -DestinationPath $stage
Copy-Item $bepinexLicense (Join-Path $stage 'BepInEx\LICENSE-BepInEx.txt')
$pluginDir = Join-Path $stage 'BepInEx\plugins\STRemapEnableMod'
New-Item -ItemType Directory -Force $pluginDir | Out-Null
Copy-Item $dll $pluginDir
Copy-Item (Join-Path $root 'README.md')              (Join-Path $pluginDir 'README.md')
Copy-Item (Join-Path $root 'LICENSE')                (Join-Path $pluginDir 'LICENSE')
Copy-Item (Join-Path $root 'THIRD-PARTY-NOTICES.md') (Join-Path $pluginDir 'THIRD-PARTY-NOTICES.md')

$zip = Join-Path $dist "STRemapEnableMod-v$version.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip  # '*' includes .doorstop_version on Windows
Remove-Item $stage -Recurse -Force
Write-Host "`nRelease: $zip"

if ($Install) {
    $target = Join-Path $GameDir 'BepInEx\plugins\STRemapEnableMod'
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item $dll $target -Force
    Write-Host "Installed to $target"
}
