$ErrorActionPreference = "Stop"
$source = Join-Path $PSScriptRoot "../variants/modules/SpawnReplacement/SpawnSite.cs"
$fixture = Join-Path $PSScriptRoot "SpawnSiteFixture.cs"
Add-Type -Path @($source, $fixture)
[FTKTargetEntityFilter.Variant.SpawnReplacement.SpawnReplacementService]::RunChecks()
Write-Output "Spawn site regression checks passed."
