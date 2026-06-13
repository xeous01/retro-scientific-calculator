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
    $lines.Add("# Smoke 테스트 리포트")
    $lines.Add('')
    $lines.Add("**판정:** $verdict")
    $lines.Add("**시작:** $($smokeStart.ToString('o'))")
    $lines.Add("**종료:** " + (Get-Date).ToString('o'))
    $lines.Add('')
    $lines.Add('| 단계 | 상태 | 상세 |')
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

function Set-DevicePortrait() {
    & $adb -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
    & $adb -s $serial shell settings put system user_rotation 0 | Out-Null
    Start-Sleep -Milliseconds 1500
}

function Capture([string]$label) {
    & $deploy -Action capture -Target emulator -DeviceSerial $serial -Label "smoke-$label" | Out-Null
}

function Dump() {
    & $adb -s $serial shell uiautomator dump /sdcard/ui.xml | Out-Null
    & $adb -s $serial pull /sdcard/ui.xml (Join-Path $root '.agent-loop\ui.xml') | Out-Null
    return Get-Content (Join-Path $root '.agent-loop\ui.xml') -Raw
}

function Find-BoundsByResourceSuffix([string]$xml, [string]$suffix) {
    $escaped = [regex]::Escape($suffix)
    $match = [regex]::Match($xml, "resource-id=""[^""]*:id/$escaped""[^>]*bounds=""\[(\d+),(\d+)\]\[(\d+),(\d+)\]""")
    if (-not $match.Success) {
        return $null
    }

    return [pscustomobject]@{
        left = [int]$match.Groups[1].Value
        top = [int]$match.Groups[2].Value
        right = [int]$match.Groups[3].Value
        bottom = [int]$match.Groups[4].Value
    }
}

function TapByResourceSuffix([string]$suffix, [string]$label) {
    $xml = Dump
    $bounds = Find-BoundsByResourceSuffix $xml $suffix
    if ($null -eq $bounds) {
        Fail-Smoke $label "UI dump에서 '$suffix' AutomationId를 찾지 못함"
    }

    $x = [int](($bounds.left + $bounds.right) / 2)
    $y = [int](($bounds.top + $bounds.bottom) / 2)
    Tap $x $y
}

function AssertResourceSuffixExists([string]$xml, [string]$suffix, [string]$label) {
    if ($null -eq (Find-BoundsByResourceSuffix $xml $suffix)) {
        Fail-Smoke $label "UI dump에서 '$suffix' AutomationId를 찾지 못함"
    }

    Record $label 'OK' "'$suffix' AutomationId 확인"
    Write-Host "[smoke OK] $label"
}

function AssertUiContains([string]$xml, [string]$pattern, [string]$label) {
    if ($xml -notmatch [regex]::Escape($pattern)) {
        Fail-Smoke $label "UI dump에서 '$pattern' 문구를 찾지 못함"
    }
    Record $label 'OK' "'$pattern' 문구 확인"
    Write-Host "[smoke OK] $label"
}

Write-Host "==> Smoke 1/7: cold launch via Deploy-AndCapture run"
& $deploy -Action run -Target emulator -DeviceSerial $serial | Out-Null
Start-Sleep -Seconds 2
Set-DevicePortrait

Write-Host "==> Smoke 2/7: type 1024*768 then ="
TapByResourceSuffix 'Key_Clear' 'clear key'
TapByResourceSuffix 'Key_1' 'digit 1'
TapByResourceSuffix 'Key_0' 'digit 0'
TapByResourceSuffix 'Key_2' 'digit 2'
TapByResourceSuffix 'Key_4' 'digit 4'
TapByResourceSuffix 'Key_Multiply' 'multiply key'
TapByResourceSuffix 'Key_7' 'digit 7'
TapByResourceSuffix 'Key_6' 'digit 6'
TapByResourceSuffix 'Key_8' 'digit 8'
TapByResourceSuffix 'Key_Equals' 'equals key'
Capture '01-after-equals'

$xml = Dump
AssertUiContains $xml 'DEG' '각도 표시 확인'

Write-Host "==> Smoke 3/7: press M+ (memory add/store)"
# Coordinates inside SCI panel are only valid when SCI is toggled on.
# Toggle SCI first.
TapByResourceSuffix 'Toolbar_Sci' 'toggle SCI'
Start-Sleep -Milliseconds 500
$xml = Dump
AssertResourceSuffixExists $xml 'Key_MAdd' 'M+ 메모리 키 표시 확인'
TapByResourceSuffix 'Key_MAdd' 'M+ 메모리 키'
Capture '02-memory-stored'
$xml = Dump
AssertUiContains $xml 'M=' 'LCD 메모리 표시 확인'

Write-Host "==> Smoke 4/7: open History sheet via HIST"
TapByResourceSuffix 'Toolbar_Hist' 'open history'
Start-Sleep -Milliseconds 800
Capture '03-history-open'
$xml = Dump
AssertResourceSuffixExists $xml 'History_SearchBar' '히스토리 검색창 표시 확인'
AssertResourceSuffixExists $xml 'History_ExportCsv' 'CSV 내보내기 버튼 표시 확인'

Write-Host "==> Smoke 5/7: search history for the digit 9"
TapByResourceSuffix 'History_SearchBar' 'history search bar'
Start-Sleep -Milliseconds 400
& $adb -s $serial shell input text "9" | Out-Null
Start-Sleep -Milliseconds 600
Capture '04-search-filter'

Write-Host "==> Smoke 6/7: close history, rotate to landscape"
TapByResourceSuffix 'History_Close' 'close history'
Start-Sleep -Milliseconds 600
& $adb -s $serial shell settings put system user_rotation 1 | Out-Null
& $adb -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
Start-Sleep -Milliseconds 1500
Capture '05-landscape'

Write-Host "==> Smoke 7/7: rotate back to portrait + open Settings -> Programmer"
Set-DevicePortrait
$xml = Dump
TapByResourceSuffix 'Toolbar_Set' 'open settings'
Start-Sleep -Milliseconds 1200
TapByResourceSuffix 'Settings_ProgrammerButton' 'programmer button'
Start-Sleep -Milliseconds 1200
Capture '06-programmer'
$xml = Dump
AssertResourceSuffixExists $xml 'Programmer_FromPicker' '진수 변환 원본 선택 표시 확인'
AssertResourceSuffixExists $xml 'Programmer_ToPicker' '진수 변환 대상 선택 표시 확인'
AssertResourceSuffixExists $xml 'Programmer_Result' '진수 변환 결과 표시 확인'

& $adb -s $serial shell settings put system accelerometer_rotation 1 | Out-Null

Record '최종' 'OK' '7단계 골든패스 완료'
Write-Report 'PASS'
Write-Host "==> SMOKE PASSED"
exit 0
