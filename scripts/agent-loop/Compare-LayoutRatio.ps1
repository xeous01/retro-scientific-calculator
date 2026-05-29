<#
.SYNOPSIS
    단일 capture의 비율 메트릭을 baseline-ratios.json과 비교한다 (수동 호출용).

.DESCRIPTION
    `Analyze-AndroidDeviceMatrix.ps1 -BaselineRatiosPath ...`는 전체 매트릭스를 통째로
    처리한다. 이 스크립트는 그 일부를 수동으로 빠르게 돌려보고 싶을 때 쓴다 — 예:
    한 슬롯만 캡처 + 분석해서 baseline과 비교, 또는 임의의 두 metrics JSON 비교.

    SSIM(Compare-PngScaled)이 풀지 못한 "기종 간 비례 스케일 동일성"을, 픽셀 색이 아니라
    LCD/key/gap의 *비율*로 검증하는 도구다.

.PARAMETER CurrentMetricsPath
    Analyze가 생성한 analysis.json 또는 capture metrics만 담은 JSON.
    captures[i].metrics.ratios 또는 단일 ratios 객체를 받는다.

.PARAMETER BaselineRatiosPath
    Calculate-BaselineRatios.ps1이 만든 baseline-ratios.json.

.PARAMETER Mode
    'basic' 또는 'sci'. CurrentMetricsPath가 매트릭스 분석이면 필요.

.PARAMETER Orientation
    'portrait' 또는 'landscape'.

.PARAMETER Slug
    매트릭스 분석에서 비교할 슬러그 (생략 시 전체 슬러그를 처리).

.PARAMETER WarnPct
    WARN 임계 (기본 3.0).

.PARAMETER FailPct
    FAIL 임계 (기본 7.0).

.EXAMPLE
    pwsh -NoProfile -File .\scripts\agent-loop\Compare-LayoutRatio.ps1 `
        -CurrentMetricsPath "docs\quality\ui-evidence\2026-05-29\android-device-matrix-analysis-with-ratios.json" `
        -BaselineRatiosPath "docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json" `
        -Slug galaxy_s22_ultra_user
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CurrentMetricsPath,
    [string]$BaselineJson,
    [string]$Mode,
    [string]$Orientation,
    [string]$Slug,
    [double]$WarnPct = 3.0,
    [double]$FailPct = 7.0
)

$ErrorActionPreference = 'Stop'

# Analyze의 Compare-RatiosToBaseline 등 함수를 먼저 import (dot-source가 param 변수를 덮어쓰지 못하도록 여기서).
. (Join-Path $PSScriptRoot 'Analyze-AndroidDeviceMatrix.ps1') -AsLibrary

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $BaselineJson) {
    $BaselineJson = Join-Path $repoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json'
}
if (-not (Test-Path -LiteralPath $CurrentMetricsPath)) { throw "Current metrics not found: $CurrentMetricsPath" }
if (-not (Test-Path -LiteralPath $BaselineJson)) { throw "Baseline ratios not found: $BaselineJson" }

$baseline = Get-Content $BaselineJson -Raw | ConvertFrom-Json
$current  = Get-Content $CurrentMetricsPath  -Raw | ConvertFrom-Json

# 입력이 매트릭스 분석 JSON인지(captures 배열 있음), 단일 ratios인지 판별.
$rows = New-Object System.Collections.Generic.List[object]
if ($current.PSObject.Properties['captures']) {
    foreach ($cap in @($current.captures)) {
        if ($Slug -and $cap.slug -ne $Slug) { continue }
        if ($Mode -and $cap.mode -ne $Mode) { continue }
        if ($Orientation -and $cap.orientation -ne $Orientation) { continue }
        if ($cap.overall -eq 'UNSUPPORTED') { continue }
        if (-not $cap.metrics -or -not $cap.metrics.ratios) { continue }
        $rows.Add([pscustomobject]@{ slug = $cap.slug; mode = $cap.mode; orientation = $cap.orientation; ratios = $cap.metrics.ratios })
    }
} else {
    # 단일 ratios 객체로 가정.
    if (-not $Mode -or -not $Orientation) {
        throw "Single-ratios 입력에는 -Mode와 -Orientation 둘 다 필요합니다."
    }
    $rows.Add([pscustomobject]@{ slug = ($Slug ?? 'custom'); mode = $Mode; orientation = $Orientation; ratios = $current })
}

if ($rows.Count -eq 0) {
    Write-Host "비교 대상이 없습니다 (slug/mode/orientation 필터 결과 0)."
    exit 0
}

Write-Host ""
Write-Host "비율 편차 비교 (임계: PASS<=${WarnPct}%, WARN<=${FailPct}%, FAIL>${FailPct}%)"
Write-Host ""

$summary = @{ PASS = 0; WARN = 0; FAIL = 0 }
foreach ($row in $rows) {
    $slotKey = "$($row.mode)-$($row.orientation)"
    $baseSlot = $baseline.slots.$slotKey
    if (-not $baseSlot) {
        Write-Host "[$($row.slug) $($row.mode) $($row.orientation)] baseline 슬롯 없음"
        continue
    }
    $baseHash = @{}
    foreach ($prop in $baseSlot.PSObject.Properties) {
        if ($prop.Name -eq 'rawDp') { continue }
        $baseHash[$prop.Name] = $prop.Value
    }
    $cmp = Compare-RatiosToBaseline $row.ratios $baseHash $WarnPct $FailPct
    $summary[$cmp.verdict] += 1
    Write-Host "[$($row.slug) $($row.mode) $($row.orientation)] $($cmp.verdict)"
    foreach ($d in $cmp.deviations) {
        $tag = if ($d.verdict -eq 'PASS') { '  ' } else { $d.verdict.PadRight(4) }
        Write-Host ("    {0} {1,-30} {2,8:N5} vs {3,8:N5}  편차 {4,6:N2}%" -f $tag, $d.metric, $d.baseline, $d.current, $d.deviation)
    }
}

Write-Host ""
Write-Host "Summary: PASS=$($summary['PASS']), WARN=$($summary['WARN']), FAIL=$($summary['FAIL'])"
