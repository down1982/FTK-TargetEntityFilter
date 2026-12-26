param(
    [string]$Version = "1.2.0",
    [string]$Configuration = "Release",
    [string]$RepoUrl = "https://github.com/down1982/FTK-TargetEntityFilter"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$distDir = Join-Path $repoRoot "dist"

& (Join-Path $PSScriptRoot "verify-locales.ps1") -RepoRoot $repoRoot
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (Test-Path $distDir) { Remove-Item $distDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

# 1. Generate bilingual Nexus BBCode description
$en = Get-Content (Join-Path $repoRoot "locales\en-US.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$zh = Get-Content (Join-Path $repoRoot "locales\zh-CN.json") -Raw -Encoding UTF8 | ConvertFrom-Json

function Render-Template($path) {
    $t = Get-Content $path -Raw -Encoding UTF8
    $t = $t.Replace("{{VERSION}}", $Version)
    $t = $t.Replace("{{REPO_URL}}", $RepoUrl)
    $t = $t.Replace("{{MOD_NAME_EN}}", [string]$en.'mod.name')
    $t = $t.Replace("{{SUMMARY_EN}}", [string]$en.'mod.summary')
    $t = $t.Replace("{{MOD_NAME_ZH}}", [string]$zh.'mod.name')
    $t = $t.Replace("{{SUMMARY_ZH}}", [string]$zh.'mod.summary')
    return $t
}

$bbEn = Render-Template (Join-Path $repoRoot "packaging\nexus\description.en.bbcode.tmpl")
$bbZh = Render-Template (Join-Path $repoRoot "packaging\nexus\description.zh.bbcode.tmpl")
$bbFull = $bbEn.TrimEnd() + "`r`n`r`n" + $bbZh.TrimEnd() + "`r`n"
$bbOut = Join-Path $distDir "nexus-description.bbcode.txt"
[System.IO.File]::WriteAllText($bbOut, $bbFull, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "[OK] Generated Nexus BBCode: $bbOut" -ForegroundColor Green

# 2. Check compiled DLLs (if built locally, also build Standalone ZIP + FOMOD ZIP)
$coreDll = Join-Path $repoRoot "core\FTKTargetEntityFilter.Core\bin\$Configuration\net35\FTKTargetEntityFilter.Core.dll"
$varDll = Join-Path $repoRoot "variants\modules\SpawnReplacement\bin\$Configuration\net35\FTKTargetEntityFilter.Variant.SpawnReplacement.dll"

if ((Test-Path $coreDll) -and (Test-Path $varDll)) {
    # --- Standalone ZIP (Single-Player Recommended layout) ---
    $standaloneStage = Join-Path $distDir "_stage_standalone"
    $saPluginDir = Join-Path $standaloneStage "BepInEx\plugins\FTKTargetEntityFilter"
    $saCfgDir = Join-Path $standaloneStage "BepInEx\config"
    New-Item -ItemType Directory -Force -Path "$saPluginDir\locales", "$saPluginDir\rules", $saCfgDir | Out-Null

    Copy-Item $coreDll $saPluginDir
    Copy-Item $varDll $saPluginDir
    Copy-Item (Join-Path $repoRoot "locales\*.json") "$saPluginDir\locales"
    Copy-Item (Join-Path $repoRoot "rules\*.rules.json") "$saPluginDir\rules"
    Copy-Item (Join-Path $repoRoot "variants\presets\singleplayer-spawn-replace\com.eyelocal.ftk.targetentityfilter.cfg") $saCfgDir
    Copy-Item (Join-Path $repoRoot "README.md") $standaloneStage
    Copy-Item (Join-Path $repoRoot "README.zh-CN.md") $standaloneStage
    Copy-Item (Join-Path $repoRoot "LICENSE") $standaloneStage

    $standaloneZip = Join-Path $distDir "FTKTargetEntityFilter-v$Version-Standalone.zip"
    Compress-Archive -Path "$standaloneStage\*" -DestinationPath $standaloneZip -Force
    Remove-Item $standaloneStage -Recurse -Force
    Write-Host "[OK] Packaged Standalone ZIP: $standaloneZip" -ForegroundColor Green

    # --- FOMOD ZIP (Vortex / MO2 Installer layout) ---
    $fomodStage = Join-Path $distDir "_stage_fomod"
    New-Item -ItemType Directory -Force -Path `
        "$fomodStage\fomod", `
        "$fomodStage\Core\locales", `
        "$fomodStage\Core\rules", `
        "$fomodStage\VariantSpawn", `
        "$fomodStage\Presets" | Out-Null

    Copy-Item (Join-Path $repoRoot "packaging\fomod\info.xml") "$fomodStage\fomod\"
    Copy-Item (Join-Path $repoRoot "packaging\fomod\ModuleConfig.xml") "$fomodStage\fomod\"
    Copy-Item $coreDll "$fomodStage\Core\"
    Copy-Item (Join-Path $repoRoot "locales\*.json") "$fomodStage\Core\locales\"
    Copy-Item (Join-Path $repoRoot "rules\*.rules.json") "$fomodStage\Core\rules\"
    Copy-Item $varDll "$fomodStage\VariantSpawn\"
    Copy-Item (Join-Path $repoRoot "variants\presets\*") "$fomodStage\Presets\" -Recurse

    $fomodZip = Join-Path $distDir "FTKTargetEntityFilter-v$Version-FOMOD.zip"
    Compress-Archive -Path "$fomodStage\*" -DestinationPath $fomodZip -Force
    Remove-Item $fomodStage -Recurse -Force
    Write-Host "[OK] Packaged FOMOD ZIP: $fomodZip" -ForegroundColor Green
} else {
    Write-Host "[INFO] Compiled DLLs not found (e.g. cloud CI without game assemblies). Skipping binary ZIP creation." -ForegroundColor Yellow
}
