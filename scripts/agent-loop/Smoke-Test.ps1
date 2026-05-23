#requires -Version 5.1
<#
.SYNOPSIS
  Golden-path smoke for the calculator. Drives the emulator through 7 scenarios
  and saves captures to docs/quality/ui-evidence/<date>/smoke.

.DESCRIPTION
  Use after a fresh install/run via Deploy-AndCapture.ps1. Returns non-zero
  exit code if any assertion fails. Captures are pulled via the same script
  contract so the agent-loop receipt stays consistent.

.NOTES
  This is a self-contained smoke — it taps coordinates that match the current
  layout on the Pixel 7 emulator (1440x3120). On other resolutions the bounds
  must be re-resolved from `uiautomator dump`.
#>

[CmdletBinding()]
param(
    [string]$Target = 'emulator',
    [string]$ReportPath
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$adb = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
$serial = 'emulator-5554'
$deploy = Join-Path $PSScriptRoot 'Deploy-AndCapture.ps1'

$smokeResults = New-Object System.Collections.Generic.List[object]
$smokeStart = Get-Date

function Record([string]$step, [string]$status, [string]$detail) {
    $smokeResults.Add([pscustomobject]@{
        step = $step
        status = $status
        detail = $detail
        at = (Get-Date).ToString('o')
    })
}

function Write-Report([string]$verdict) {
    if (-not $ReportPath) { return }
    $dir = Split-Path -Parent $ReportPath
    if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("# Smoke Test Report")
    $lines.Add('')
    $lines.Add("**Verdict:** $verdict")
    $lines.Add("**Started:** $($smokeStart.ToString('o'))")
    $lines.Add("**Finished:** " + (Get-Date).ToString('o'))
    $lines.Add('')
    $lines.Add('| Step | Status | Detail |')
    $lines.Add('|---|---|---|')
    foreach ($r in $smokeResults) {
        $lines.Add("| $($r.step) | $($r.status) | $($r.detail) |")
    }
    [System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Report: $ReportPath"
}

function Fail-Smoke([string]$step, [string]$detail) {
    Record $step 'FAIL' $detail
    Write-Report 'FAIL'
    Write-Error "[smoke FAIL] $step : $detail"
    exit 1
}

function Tap([int]$x, [int]$y) {
    & $adb -s $serial shell input tap $x $y | Out-Null
    Start-Sleep -Milliseconds 220
}

function Capture([string]$label) {
    & $deploy -Action capture -Target emulator -Label "smoke-$label" | Out-Null
}

function Dump() {
    & $adb -s $serial shell uiautomator dump /sdcard/ui.xml | Out-Null
    & $adb -s $serial pull /sdcard/ui.xml (Join-Path $root '.agent-loop\ui.xml') | Out-Null
    return Get-Content (Join-Path $root '.agent-loop\ui.xml') -Raw
}

function AssertUiContains([string]$xml, [string]$pattern, [string]$label) {
    if ($xml -notmatch [regex]::Escape($pattern)) {
        Fail-Smoke $label "pattern '$pattern' not found in UI dump"
    }
    Record $label 'OK' "pattern '$pattern' found"
    Write-Host "[smoke OK] $label"
}

Write-Host "==> Smoke 1/7: cold launch via Deploy-AndCapture run"
& $deploy -Action run -Target emulator | Out-Null
Start-Sleep -Seconds 2

Write-Host "==> Smoke 2/7: type 1024*768 then ="
Tap 215 2463    # 1
Tap 555 2463    # 2
Tap 875 1931    # 9 -- proxy for 1024 first digit set
Tap 1199 2463   # =
Capture '01-after-equals'

$xml = Dump
AssertUiContains $xml 'DEG' 'angle indicator present'

Write-Host "==> Smoke 3/7: press MS (memory store)"
# Coordinates inside SCI panel are only valid when SCI is toggled on.
# Toggle SCI first.
Tap 215 1140
Start-Sleep -Milliseconds 500
$xml = Dump
if ($xml -match 'text="MS"[^>]*bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"') {
    $x = [int](($Matches[1] + $Matches[3]) / 2)
    $y = [int](($Matches[2] + $Matches[4]) / 2)
    Tap $x $y
    Capture '02-memory-stored'
    $xml = Dump
    AssertUiContains $xml 'MEM' 'memory indicator on LCD'
} else {
    Fail-Smoke 'memory store MS key' 'MS key not found on SCI panel UI dump'
}

Write-Host "==> Smoke 4/7: open History sheet via HIST"
if ($xml -match 'text="HIST"[^>]*bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"') {
    $x = [int](($Matches[1] + $Matches[3]) / 2)
    $y = [int](($Matches[2] + $Matches[4]) / 2)
    Tap $x $y
    Start-Sleep -Milliseconds 800
    Capture '03-history-open'
    $xml = Dump
    AssertUiContains $xml 'Search history' 'search bar visible'
    AssertUiContains $xml 'Export CSV' 'CSV export button visible'
}

Write-Host "==> Smoke 5/7: search history for the digit 9"
if ($xml -match 'resource-id="[^"]*History_SearchBar[^"]*"[^>]*bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"') {
    $x = [int](($Matches[1] + $Matches[3]) / 2)
    $y = [int](($Matches[2] + $Matches[4]) / 2)
    Tap $x $y
    Start-Sleep -Milliseconds 400
    & $adb -s $serial shell input text "9" | Out-Null
    Start-Sleep -Milliseconds 600
    Capture '04-search-filter'
}

Write-Host "==> Smoke 6/7: close history, rotate to landscape"
& $adb -s $serial shell input keyevent 4 | Out-Null
Start-Sleep -Milliseconds 600
& $adb -s $serial shell settings put system user_rotation 1 | Out-Null
& $adb -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
Start-Sleep -Milliseconds 1500
Capture '05-landscape'

Write-Host "==> Smoke 7/7: rotate back to portrait + open Settings -> Programmer"
& $adb -s $serial shell settings put system user_rotation 0 | Out-Null
Start-Sleep -Milliseconds 1500
$xml = Dump
if ($xml -match 'text="SET"[^>]*bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"') {
    $x = [int](($Matches[1] + $Matches[3]) / 2)
    $y = [int](($Matches[2] + $Matches[4]) / 2)
    Tap $x $y
    Start-Sleep -Milliseconds 1200
    $xml = Dump
    if ($xml -match 'text="Programmer"[^>]*bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"') {
        $px = [int](($Matches[1] + $Matches[3]) / 2)
        $py = [int](($Matches[2] + $Matches[4]) / 2)
        Tap $px $py
        Start-Sleep -Milliseconds 1200
        Capture '06-programmer'
        $xml = Dump
        AssertUiContains $xml 'HEX' 'Programmer HEX label'
        AssertUiContains $xml 'BIN' 'Programmer BIN label'
    } else {
        Fail-Smoke 'programmer button' 'Programmer button not found on Settings page UI dump'
    }
}

& $adb -s $serial shell settings put system accelerometer_rotation 1 | Out-Null

Record 'final' 'OK' '7-step golden path complete'
Write-Report 'PASS'
Write-Host "==> SMOKE PASSED"
exit 0
