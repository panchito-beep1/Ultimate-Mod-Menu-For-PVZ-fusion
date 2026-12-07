# build-and-deploy.ps1
#
# Builds the Ultimate Mod Menu in Release mode and auto-deploys it into the
# PVZ Fusion game folder. The project's DeployMod MSBuild target copies:
#   <GameDir>\Mods\UltimateModMenu.dll
#   <GameDir>\UserLibs\*.dll  (ImGui.NET, Vortice, SharpGen, cimgui)
#
# Usage:
#   ./build-and-deploy.ps1
#   ./build-and-deploy.ps1 -GameDir "D:\Games\PVZ Fusion"
#   ./build-and-deploy.ps1 -Configuration Debug
#
# If -GameDir is omitted the script tries, in order:
#   1. The parent of this script (when the project lives inside the game folder).
#   2. This script's own folder.
#   3. The default path below.

param(
    [string]$GameDir = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $scriptDir "PVZFusionModMenu.csproj"

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    $parent = Split-Path -Parent $scriptDir
    if (Test-Path (Join-Path $parent "PlantsVsZombiesRH.exe")) {
        $GameDir = $parent
    }
    elseif (Test-Path (Join-Path $scriptDir "PlantsVsZombiesRH.exe")) {
        $GameDir = $scriptDir
    }
    else {
        $GameDir = "C:\Users\User\Downloads\PVZ fusion"
    }
}

if (-not (Test-Path (Join-Path $GameDir "PlantsVsZombiesRH.exe"))) {
    Write-Warning "PlantsVsZombiesRH.exe was not found in '$GameDir'."
    Write-Warning "Pass -GameDir pointing at the folder that contains the game executable."
}

Write-Host "==> Building Ultimate Mod Menu ($Configuration)" -ForegroundColor Cyan
Write-Host "    Project : $projectPath"
Write-Host "    GameDir : $GameDir"

& dotnet build $projectPath -c $Configuration -p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

$deployed = Join-Path $GameDir "Mods\UltimateModMenu.dll"
if (Test-Path $deployed) {
    Write-Host "==> Deployed: $deployed" -ForegroundColor Green
}
else {
    Write-Warning "Build succeeded but the DLL was not found at '$deployed'."
}

Write-Host ""
Write-Host "Launch PlantsVsZombiesRH.exe and press INSERT or F1 to open the menu." -ForegroundColor Green
