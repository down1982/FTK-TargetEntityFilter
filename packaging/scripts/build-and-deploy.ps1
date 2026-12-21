param(
    [string]$Configuration = "Release",
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\For The King",
    [string]$Preset = "singleplayer-spawn-replace"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path

# 1. Verify locales, FOMOD XML, and sanitization guardrails first
& (Join-Path $PSScriptRoot "verify-locales.ps1") -RepoRoot $repoRoot
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# 2. Verify toolchain and BepInEx presence
$sdks = & dotnet --list-sdks 2>$null
if (-not $sdks) {
    Write-Error ".NET SDK is not installed. Please install .NET 8 SDK first."
    exit 1
}

if (-not (Test-Path (Join-Path $GameDir "BepInEx\core\BepInEx.dll"))) {
    Write-Error "BepInEx 5 was not found at '$GameDir\BepInEx\core\BepInEx.dll'."
    exit 1
}

# Remove legacy monolithic DLL if present to avoid duplicate BepInPlugin GUID conflicts
$legacyDll = Join-Path $GameDir "BepInEx\plugins\FTKTargetEntityFilter\FTKTargetEntityFilter.dll"
if (Test-Path $legacyDll) {
    Remove-Item $legacyDll -Force
    Write-Host "Removed legacy monolithic DLL to prevent duplicate plugin loading." -ForegroundColor Yellow
}

# 3. Build Core + Variant modules
$coreProj = Join-Path $repoRoot "core\FTKTargetEntityFilter.Core\FTKTargetEntityFilter.Core.csproj"
$variantProj = Join-Path $repoRoot "variants\modules\SpawnReplacement\FTKTargetEntityFilter.Variant.SpawnReplacement.csproj"

Write-Host "Building Core ($Configuration)..." -ForegroundColor Cyan
& dotnet build $coreProj -c $Configuration "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Building SpawnReplacement Variant ($Configuration)..." -ForegroundColor Cyan
& dotnet build $variantProj -c $Configuration "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# 4. Deploy zero-contact player config preset cleanly
$presetCfg = Join-Path $repoRoot "variants\presets\$Preset\com.eyelocal.ftk.targetentityfilter.cfg"
$targetCfg = Join-Path $GameDir "BepInEx\config\com.eyelocal.ftk.targetentityfilter.cfg"
if (Test-Path $presetCfg) {
    Copy-Item $presetCfg $targetCfg -Force
    Write-Host "Applied zero-contact preset '$Preset' -> $targetCfg" -ForegroundColor Green
}

Write-Host "Modular build & deploy complete!" -ForegroundColor Green
