param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
)

$ErrorActionPreference = "Stop"
$failed = $false

function Fail($msg) {
    Write-Host "[FAIL] $msg" -ForegroundColor Red
    $script:failed = $true
}

function Pass($msg) {
    Write-Host "[OK]   $msg" -ForegroundColor Green
}

Write-Host "=== 1. Bilingual Documentation Pair Check ==="
$docPairs = @(
    @("README.md", "README.zh-CN.md"),
    @("CONTRIBUTING.md", "CONTRIBUTING.zh-CN.md"),
    @("CHANGELOG.md", "CHANGELOG.zh-CN.md")
)
foreach ($pair in $docPairs) {
    $a = Join-Path $RepoRoot $pair[0]
    $b = Join-Path $RepoRoot $pair[1]
    if ((Test-Path $a) -and (Test-Path $b)) {
        Pass "$($pair[0]) <-> $($pair[1])"
    } else {
        Fail "Missing bilingual doc pair: $($pair[0]) / $($pair[1])"
    }
}

Write-Host "=== 2. Locale JSON Parity & Placeholder Check ==="
$enPath = Join-Path $RepoRoot "locales\en-US.json"
$zhPath = Join-Path $RepoRoot "locales\zh-CN.json"

if (-not (Test-Path $enPath) -or -not (Test-Path $zhPath)) {
    Fail "locales/en-US.json and locales/zh-CN.json are both required."
} else {
    try {
        $enObj = Get-Content $enPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $zhObj = Get-Content $zhPath -Raw -Encoding UTF8 | ConvertFrom-Json

        $enProps = @{}
        foreach ($p in $enObj.PSObject.Properties) { $enProps[$p.Name] = [string]$p.Value }
        $zhProps = @{}
        foreach ($p in $zhObj.PSObject.Properties) { $zhProps[$p.Name] = [string]$p.Value }

        $missingInZh = $enProps.Keys | Where-Object { -not $zhProps.ContainsKey($_) }
        $missingInEn = $zhProps.Keys | Where-Object { -not $enProps.ContainsKey($_) }

        if ($missingInZh.Count -gt 0) {
            Fail "Keys missing in zh-CN.json: $($missingInZh -join ', ')"
        }
        if ($missingInEn.Count -gt 0) {
            Fail "Keys missing in en-US.json: $($missingInEn -join ', ')"
        }

        $emptyCount = 0
        $placeholderMismatch = 0
        foreach ($k in $enProps.Keys) {
            if ([string]::IsNullOrEmpty($enProps[$k].Trim())) {
                Fail "Empty value in en-US.json for key '$k'"
                $emptyCount++
            }
            if ($zhProps.ContainsKey($k)) {
                if ([string]::IsNullOrEmpty($zhProps[$k].Trim())) {
                    Fail "Empty value in zh-CN.json for key '$k'"
                    $emptyCount++
                }
                $enPh = ([regex]::Matches($enProps[$k], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object -Unique) -join ','
                $zhPh = ([regex]::Matches($zhProps[$k], '\{\d+\}') | ForEach-Object { $_.Value } | Sort-Object -Unique) -join ','
                if ($enPh -ne $zhPh) {
                    Fail "Placeholder mismatch for key '$k': en-US=[$enPh] vs zh-CN=[$zhPh]"
                    $placeholderMismatch++
                }
            }
        }

        if ($missingInZh.Count -eq 0 -and $missingInEn.Count -eq 0 -and $emptyCount -eq 0 -and $placeholderMismatch -eq 0) {
            Pass "en-US.json and zh-CN.json match 100% ($($enProps.Count) keys, all placeholders verified)."
        }
    } catch {
        Fail "Failed to parse locale JSON: $_"
    }
}

Write-Host "=== 3. FOMOD XML Validation ==="
foreach ($xmlRel in @("packaging\fomod\info.xml", "packaging\fomod\ModuleConfig.xml")) {
    $xp = Join-Path $RepoRoot $xmlRel
    if (Test-Path $xp) {
        try {
            [xml]$doc = Get-Content $xp -Raw -Encoding UTF8
            Pass "Valid XML: $xmlRel"
        } catch {
            Fail "Invalid XML in ${xmlRel}: $_"
        }
    }
}

Write-Host "=== 4. Zero-Leak Sanitization Guardrail ==="
$rulesDir = Join-Path $RepoRoot "rules"
$guardedTokens = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
if (Test-Path $rulesDir) {
    Get-ChildItem $rulesDir -Filter "*.rules.json" -File | ForEach-Object {
        try {
            $rObj = Get-Content $_.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
            foreach ($prop in $rObj.PSObject.Properties) {
                if ($prop.Name -in @("coreEnemyIds", "hybridEnemyIds", "coreAssetPrefixes", "hybridAssetPrefixes", "hybridTalkingHeadIds")) {
                    foreach ($item in $prop.Value) {
                        $tok = [string]$item
                        if ($tok.Length -ge 5) { [void]$guardedTokens.Add($tok) }
                    }
                }
            }
        } catch {
            Fail "Invalid rule JSON in $($_.Name): $_"
        }
    }
}

if ($guardedTokens.Count -gt 0) {
    $scanExts = @(".cs", ".md", ".json", ".xml", ".tmpl", ".yml", ".yaml")
    $publicFiles = Get-ChildItem $RepoRoot -Recurse -File | Where-Object {
        $rel = ($_.FullName.Substring($RepoRoot.Length + 1)) -replace '\\', '/'
        ($scanExts -contains $_.Extension.ToLowerInvariant()) -and
        ($rel -notlike "rules/*") -and
        ($rel -notlike ".git/*") -and
        ($rel -notlike "*/bin/*") -and
        ($rel -notlike "*/obj/*") -and
        ($rel -notlike "dist/*")
    }

    $leakCount = 0
    foreach ($pf in $publicFiles) {
        $text = [System.IO.File]::ReadAllText($pf.FullName, [System.Text.Encoding]::UTF8)
        foreach ($tok in $guardedTokens) {
            if ($text.IndexOf($tok, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
                $rel = $pf.FullName.Substring($RepoRoot.Length + 1)
                Fail "Sanitization leak detected in public file '$rel' (matched guarded rule token)."
                $leakCount++
                break
            }
        }
    }
    if ($leakCount -eq 0) {
        Pass "Zero guarded rule tokens leaked across $($publicFiles.Count) public source/doc/locale files."
    }
} else {
    Pass "No external rule packs found to audit (template baseline)."
}

if ($failed) {
    Write-Host "Verification FAILED." -ForegroundColor Red
    exit 1
}

Write-Host "All checks PASSED." -ForegroundColor Green
exit 0
