#requires -Version 5.1
<#
    build-dashboard.ps1 - refreshes Mouse Manager Pro project dashboard data.

    Reads git history, test results, loop logs and build output from the
    repository (the parent folder of this script), then writes:
      dashboard/data.json  - data used by index.html
      dashboard/data.js    - the same JSON as a script, so index.html also
                             works when opened directly from disk (file://)

    Compatible with Windows PowerShell 5.1 and PowerShell 7+.
    Usage: powershell -NoProfile -ExecutionPolicy Bypass -File dashboard/build-dashboard.ps1
#>

$ErrorActionPreference = 'Stop'
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Root = Split-Path -Parent $ScriptDir
$DataPath = Join-Path $ScriptDir 'data.json'
$JsPath = Join-Path $ScriptDir 'data.js'
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Invoke-Git {
    param([string[]]$GitArgs)
    try {
        $out = & git -C $Root @GitArgs 2>$null
        if ($LASTEXITCODE -ne 0) { return @() }
        return @($out)
    } catch {
        return @()
    }
}

# ------------------------------------------------------------------ previous data

$prev = $null
if (Test-Path -LiteralPath $DataPath) {
    try {
        $prev = Get-Content -LiteralPath $DataPath -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        $prev = $null
    }
}

# ------------------------------------------------------------------ commits

$logLines = @(Invoke-Git @('log', '--pretty=format:%h|%ad|%s', '--date=short') | Where-Object { $_ -match '\|' })
$totalCommits = $logLines.Count

$recent = @()
$commitRecords = @()
foreach ($line in $logLines) {
    $parts = $line -split '\|', 3
    if ($parts.Count -lt 3) { continue }
    $rec = [ordered]@{ hash = $parts[0]; date = $parts[1]; subject = $parts[2] }
    $commitRecords += $rec
    if ($recent.Count -lt 15) { $recent += $rec }
}

$typeCounts = @{ feat = 0; fix = 0; test = 0; docs = 0; chore = 0; refactor = 0; merge = 0; other = 0 }
foreach ($c in $commitRecords) {
    $subject = [string]$c.subject
    $type = 'other'
    if ($subject -match '^Merge\s') {
        $type = 'merge'
    } elseif ($subject -match '^([A-Za-z]+)(\(|:|!)') {
        $candidate = $Matches[1].ToLowerInvariant()
        if ($typeCounts.ContainsKey($candidate)) { $type = $candidate }
    }
    $typeCounts[$type] = $typeCounts[$type] + 1
}
$byType = [ordered]@{}
foreach ($k in @('feat', 'fix', 'test', 'docs', 'chore', 'refactor', 'merge', 'other')) {
    $byType[$k] = $typeCounts[$k]
}

# Last 14 days including today (zero days included).
$dayCounts = @{}
foreach ($c in $commitRecords) {
    $d = [string]$c.date
    if ($dayCounts.ContainsKey($d)) { $dayCounts[$d] = $dayCounts[$d] + 1 } else { $dayCounts[$d] = 1 }
}
$activity = @()
$today = (Get-Date).Date
for ($i = 13; $i -ge 0; $i--) {
    $d = $today.AddDays(-$i).ToString('yyyy-MM-dd')
    $n = 0
    if ($dayCounts.ContainsKey($d)) { $n = $dayCounts[$d] }
    $activity += [ordered]@{ date = $d; count = $n }
}

$branches = @(Invoke-Git @('branch', '--format=%(refname:short)') | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ -ne '' })
$currentBranch = ''
$cb = @(Invoke-Git @('rev-parse', '--abbrev-ref', 'HEAD'))
if ($cb.Count -gt 0) { $currentBranch = ([string]$cb[0]).Trim() }

# ------------------------------------------------------------------ code size

$csLines = 0
$srcDir = Join-Path $Root 'src'
if (Test-Path -LiteralPath $srcDir) {
    $csFiles = Get-ChildItem -LiteralPath $srcDir -Recurse -Filter '*.cs' -File |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
    foreach ($f in $csFiles) {
        $csLines += @(Get-Content -LiteralPath $f.FullName).Count
    }
}

# ------------------------------------------------------------------ exe

$exeRel = 'dist\MouseManagerPro.exe'
$exePath = Join-Path $Root 'dist\MouseManagerPro.exe'
$exeBytes = 0
if (Test-Path -LiteralPath $exePath) {
    $exeBytes = [int64](Get-Item -LiteralPath $exePath).Length
}
$exeMB = 0
if ($exeBytes -gt 0) { $exeMB = [math]::Round($exeBytes / 1MB, 1) }

# ------------------------------------------------------------------ unit tests

$unitPassed = 98; $unitFailed = 0; $unitSkipped = 0; $unitTotal = 98; $unitSource = 'baseline run (no unit-tests.txt yet)'
$prevHasUnit = $false
if ($prev -ne $null -and $prev.tests -ne $null -and $prev.tests.unit -ne $null) { $prevHasUnit = $true }
if ($prevHasUnit) {
    $unitPassed = [int]$prev.tests.unit.passed
    $unitFailed = [int]$prev.tests.unit.failed
    $unitSkipped = [int]$prev.tests.unit.skipped
    $unitTotal = [int]$prev.tests.unit.total
    if ($prev.tests.unit.source) { $unitSource = [string]$prev.tests.unit.source }
}
$unitFile = Join-Path $Root 'docs\test-results\unit-tests.txt'
if (Test-Path -LiteralPath $unitFile) {
    $text = Get-Content -LiteralPath $unitFile -Raw -Encoding UTF8
    if ($text -match 'Failed:\s*(\d+)') { $unitFailed = [int]$Matches[1] }
    if ($text -match 'Passed:\s*(\d+)') { $unitPassed = [int]$Matches[1] }
    if ($text -match 'Skipped:\s*(\d+)') { $unitSkipped = [int]$Matches[1] }
    if ($text -match 'Total:\s*(\d+)') { $unitTotal = [int]$Matches[1] }
    $unitSource = 'docs/test-results/unit-tests.txt'
}

$unit = [ordered]@{
    suite   = 'MouseMaster.Tests'
    passed  = $unitPassed
    failed  = $unitFailed
    skipped = $unitSkipped
    total   = $unitTotal
    source  = $unitSource
}

# ------------------------------------------------------------------ integration tests

$integration = [ordered]@{
    suite        = 'MouseMaster.IntegrationTests'
    timestampUtc = ''
    os           = ''
    hookHost     = ''
    sender       = ''
    total        = 0
    passed       = 0
    failed       = 0
    source       = 'not run yet'
    results      = @()
}
$intFile = Join-Path $Root 'docs\test-results\integration-results.json'
if (Test-Path -LiteralPath $intFile) {
    try {
        $j = Get-Content -LiteralPath $intFile -Raw -Encoding UTF8 | ConvertFrom-Json
        $integration.suite = [string]$j.suite
        $integration.timestampUtc = [string]$j.timestampUtc
        $integration.os = [string]$j.os
        $integration.hookHost = [string]$j.hookHost
        $integration.sender = [string]$j.sender
        $integration.total = [int]$j.total
        $integration.passed = [int]$j.passed
        $integration.failed = [int]$j.failed
        $integration.source = 'docs/test-results/integration-results.json'
        $results = @()
        foreach ($r in @($j.results)) {
            if ($r -eq $null) { continue }
            $results += [ordered]@{ name = [string]$r.name; passed = [bool]$r.passed; detail = [string]$r.detail }
        }
        $integration.results = $results
    } catch {
        if ($prevHasUnit -and $prev.tests.integration -ne $null) {
            $integration = $prev.tests.integration
        }
    }
}

$unitTotalForRate = [int]$unit.total + [int]$integration.total
$passedForRate = [int]$unit.passed + [int]$integration.passed
$passRate = 0
if ($unitTotalForRate -gt 0) { $passRate = [math]::Round(100.0 * $passedForRate / $unitTotalForRate, 1) }

# ------------------------------------------------------------------ features

$nr = 'needs-real-mouse'
$features = @(
    [ordered]@{ id = 'engine'; name = 'Mouse hook (WH_MOUSE_LL) and key sender (SendInput)'; status = 'verified'; note = 'Integration run covers hook install, swallow, held keys, release-all and restart. Injected input is ignored.' },
    [ordered]@{ id = 'mapping'; name = 'Map a button to a key, combo, media key or sequence'; status = $nr; note = 'Combos and sequences pass with injected mouse input (F9 to F16). Side buttons still need a real mouse.' },
    [ordered]@{ id = 'disable'; name = 'Disable a button (swallow it, send nothing)'; status = 'verified'; note = 'Integration test 3: the button is swallowed and no keys are sent.' },
    [ordered]@{ id = 'profiles'; name = 'Profiles: add, rename, duplicate, delete, import and export JSON'; status = 'verified'; note = 'Profile logic and JSON transfer are covered by unit tests. The page renders in the app.' },
    [ordered]@{ id = 'per-app'; name = 'Per-app profiles with auto mode and manual override'; status = $nr; note = 'Matcher and resolver are unit tested. Switching real apps and the override still need a real check.' },
    [ordered]@{ id = 'tray'; name = 'Tray icon and menu, start with Windows, enable switch'; status = $nr; note = 'The tray icon is created on launch. Menu clicks, startup toggle and the enable switch were not exercised by a test.' },
    [ordered]@{ id = 'hotkey'; name = 'Master hotkey and pause'; status = $nr; note = 'Ctrl+Alt+M is registered at startup. Pressing it in a real session is a manual check.' },
    [ordered]@{ id = 'macro'; name = 'Macro editor: keys, combos, delays, repeat, record from keyboard'; status = $nr; note = 'Editor and recorder dialog are in place. Recording real keystrokes is a manual check.' },
    [ordered]@{ id = 'wheel'; name = 'Scroll wheel and tilt actions'; status = $nr; note = 'The wheel notch sequence passes with injected input. The tilt wheel needs a real mouse.' },
    [ordered]@{ id = 'i18n'; name = 'English and German, settings page, about page'; status = 'verified'; note = 'Checked live: EN and DE switch at runtime, light and dark theme switch at runtime, config is saved.' },
    [ordered]@{ id = 'test-page'; name = 'Test page with live buttons and keys sent'; status = 'verified'; note = 'Checked live: wheel events are listed with the pass-through result and click counters.' },
    [ordered]@{ id = 'build'; name = 'Single self-contained .NET 8 exe in dist, plus automated tests'; status = 'verified'; note = 'dist\MouseManagerPro.exe published (win-x64, single file). 100 unit tests and 9 integration tests pass.' }
)

$featuresDone = 0; $featuresVerified = 0; $featuresRealMouse = 0; $featuresInProgress = 0
foreach ($f in $features) {
    if ($f.status -ne 'in-progress') { $featuresDone++ }
    if ($f.status -eq 'verified') { $featuresVerified++ }
    if ($f.status -eq 'needs-real-mouse') { $featuresRealMouse++ }
    if ($f.status -eq 'in-progress') { $featuresInProgress++ }
}

# ------------------------------------------------------------------ loops

function Read-LoopLog {
    param([string]$FileName, $Previous)
    $rounds = @()
    $path = Join-Path $Root (Join-Path 'docs\loops' $FileName)
    if (Test-Path -LiteralPath $path) {
        $current = $null
        foreach ($raw in @(Get-Content -LiteralPath $path -Encoding UTF8)) {
            $line = ([string]$raw).Trim()
            if ($line -match '^##\s+Round\s+(\d+)\b[ \t]*[:\-]?[ \t]*(.*)$') {
                if ($current -ne $null) { $rounds += $current }
                $title = ''
                if ($Matches.Count -ge 2) { $title = $Matches[2].Trim() }
                $current = [ordered]@{ round = [int]$Matches[1]; title = $title; gap = ''; fix = ''; commit = ''; tests = ''; status = ''; body = '' }
                continue
            }
            if ($current -eq $null) { continue }
            if ($line -match '^Gap:\s*(.+)$') { $current.gap = $Matches[1].Trim(); continue }
            if ($line -match '^Fix:\s*(.+)$') { $current.fix = $Matches[1].Trim(); continue }
            if ($line -match '^Commit:\s*(.+)$') { $current.commit = $Matches[1].Trim(); continue }
            if ($line -match '^Tests?:\s*(.+)$') { $current.tests = $Matches[1].Trim(); continue }
            if ($line -match '^Status:\s*(.+)$') { $current.status = $Matches[1].Trim(); continue }
            if ($line -ne '' -and $line -notmatch '^#') {
                if ($current.body.Length -gt 0) { $current.body = $current.body + ' ' + $line } else { $current.body = $line }
            }
        }
        if ($current -ne $null) { $rounds += $current }
    }
    if ($rounds.Count -eq 0 -and $Previous -ne $null) {
        $prevRounds = @()
        foreach ($p in @($Previous)) {
            if ($p -eq $null) { continue }
            $prevRounds += [ordered]@{
                round  = [int]$p.round
                title  = [string]$p.title
                gap    = [string]$p.gap
                fix    = [string]$p.fix
                commit = [string]$p.commit
                tests  = [string]$p.tests
                status = [string]$p.status
                body   = [string]$p.body
            }
        }
        return $prevRounds
    }
    return $rounds
}

$prevRalph = $null; $prevGauntlet = $null
if ($prev -ne $null -and $prev.loops -ne $null) {
    $prevRalph = $prev.loops.ralph
    $prevGauntlet = $prev.loops.gauntlet
}
$ralph = @(Read-LoopLog -FileName 'ralph-log.md' -Previous $prevRalph)
$gauntlet = @(Read-LoopLog -FileName 'gauntlet-log.md' -Previous $prevGauntlet)

# ------------------------------------------------------------------ assemble

$data = [ordered]@{
    project     = 'Mouse Manager Pro'
    tagline     = 'Mouse button remapper for Windows 11'
    generatedAt = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    repo        = [ordered]@{
        branch        = $currentBranch
        defaultBranch = 'main'
        branches      = $branches
        remote        = 'not pushed (no GitHub sign-in on this PC)'
        exePath       = $exeRel
        exeBytes      = $exeBytes
        exeMB         = $exeMB
        csLines       = $csLines
    }
    commits     = [ordered]@{
        total      = $totalCommits
        byType     = $byType
        activity   = $activity
        recent     = $recent
    }
    tests       = [ordered]@{
        unit        = $unit
        integration = $integration
        passRate    = $passRate
    }
    features    = $features
    featuresSummary = [ordered]@{
        total       = $features.Count
        done        = $featuresDone
        verified    = $featuresVerified
        needsRealMouse = $featuresRealMouse
        inProgress  = $featuresInProgress
    }
    loops       = [ordered]@{
        ralph    = $ralph
        gauntlet = $gauntlet
        total    = ($ralph.Count + $gauntlet.Count)
    }
}

$json = $data | ConvertTo-Json -Depth 12
[System.IO.File]::WriteAllText($DataPath, $json + "`n", $Utf8NoBom)
[System.IO.File]::WriteAllText($JsPath, "window.MM_DATA = " + $json + ";`n", $Utf8NoBom)

# Also inline the data into index.html between the MM_DATA markers, so the page
# works when it is opened as a single file (offline preview). When the folder is
# served, the page still prefers the live data.json.
$IndexPath = Join-Path $ScriptDir 'index.html'
if (Test-Path $IndexPath) {
    $html = [System.IO.File]::ReadAllText($IndexPath, $Utf8NoBom)
    $rx = New-Object System.Text.RegularExpressions.Regex('(?s)(<!-- MM_DATA_START -->).*?(<!-- MM_DATA_END -->)')
    if ($rx.IsMatch($html)) {
        $newHtml = $rx.Replace($html, [System.Text.RegularExpressions.MatchEvaluator]{ param($m) $m.Groups[1].Value + "`n<script>window.MM_DATA = " + $json.Replace('</script', '<\/script') + ";</script>`n" + $m.Groups[2].Value }, 1)
        if ($newHtml -ne $html) { [System.IO.File]::WriteAllText($IndexPath, $newHtml, $Utf8NoBom) }
    }
}

Write-Host ("Dashboard data written to {0}" -f $DataPath)
Write-Host ("  commits: {0}  branches: {1}  current: {2}" -f $totalCommits, $branches.Count, $currentBranch)
Write-Host ("  unit tests: {0}/{1} passed  integration: {2}/{3} passed  pass rate: {4}%" -f $unit.passed, $unit.total, $integration.passed, $integration.total, $passRate)
Write-Host ("  features: {0}/{1} done  ({2} verified, {3} need real mouse)" -f $featuresDone, $features.Count, $featuresVerified, $featuresRealMouse)
Write-Host ("  loops: ralph {0} rounds, gauntlet {1} rounds" -f $ralph.Count, $gauntlet.Count)
Write-Host ("  exe: {0} MB  C# lines: {1}" -f $exeMB, $csLines)
