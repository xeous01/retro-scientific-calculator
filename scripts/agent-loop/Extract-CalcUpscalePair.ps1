<#
.SYNOPSIS
    캡처에서 계산기 영역만 잘라낸 PNG와, 그걸 baseline 계산기 사이즈로 X/Y 늘린 PNG를 같이 생성한다.

.DESCRIPTION
    사용자가 직접 시각 비교(baseline-cropped vs current-upscaled)할 수 있게 다음 3장을 만든다:

      1) baseline-<mode>-<orientation>-calconly.png      — baseline에서 계산기 영역만 crop
      2) <slug>-<mode>-<orientation>-current-calconly.png — current 캡처에서 계산기 영역만 crop
      3) <slug>-<mode>-<orientation>-current-upscaled.png — current 계산기 영역을 baseline 크기로 강제 늘림 (X/Y 따로)

    같은 디자인의 비례 스케일이면 3번과 1번이 시각적으로 거의 같아 보여야 한다.
    시스템 바, 상태바, 배경 — 모두 제외하고 계산기 본체만 비교한다.

.PARAMETER EvidenceDir
    매트릭스 evidence 디렉터리 (current uidump + PNG 위치).

.PARAMETER BaselineRatiosJson
    baseline-ratios.json 경로. baseline의 framePx 좌표 포함.

.PARAMETER OutputDir
    PNG 3장 저장 경로. 기본: <EvidenceDir>/upscale-pairs

.PARAMETER Slug
    처리할 슬러그 (생략 시 전체).

.PARAMETER Mode
    'basic' / 'sci' (생략 시 둘 다).

.PARAMETER Orientation
    'portrait' / 'landscape' (생략 시 둘 다).

.EXAMPLE
    pwsh -NoProfile -File .\scripts\agent-loop\Extract-CalcUpscalePair.ps1 `
      -EvidenceDir docs\quality\ui-evidence\2026-05-29 `
      -Slug lowend_compact -Mode basic -Orientation portrait
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][Alias('EvidenceDir')][string]$CaptureDir,
    [string]$BaselineRatiosJson,
    [string]$OutputDir,
    [string]$Slug,
    [string]$Mode,
    [string]$Orientation
)

$ErrorActionPreference = 'Stop'

# Analyze 함수 import (Get-FrameInnerBounds 등 재사용).
. (Join-Path $PSScriptRoot 'Analyze-AndroidDeviceMatrix.ps1') -AsLibrary

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $BaselineRatiosJson) {
    $BaselineRatiosJson = Join-Path $repoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json'
}
if (-not (Test-Path -LiteralPath $CaptureDir))      { throw "EvidenceDir not found: $CaptureDir" }
if (-not (Test-Path -LiteralPath $BaselineRatiosJson)) { throw "Baseline ratios not found: $BaselineRatiosJson" }
if (-not $OutputDir) { $OutputDir = Join-Path $CaptureDir 'upscale-pairs' }
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

Add-Type -AssemblyName System.Drawing

$baselineRatios = Get-Content $BaselineRatiosJson -Raw | ConvertFrom-Json
$baselineDir = Split-Path -Parent (Resolve-Path -LiteralPath $BaselineRatiosJson)

function Get-CurrentBounds([string]$CaptureDir, [string]$SlugKebab, [string]$Mode, [string]$Orientation) {
    $uidumpPath = Join-Path $CaptureDir "device-$SlugKebab-$Mode-$Orientation-uidump.xml"
    if (-not (Test-Path -LiteralPath $uidumpPath)) { return $null }
    [xml]$xml = Get-Content $uidumpPath -Raw -Encoding UTF8
    $resultBounds = Get-NodeBounds $xml ':id/Lcd_Result'
    $controls = Get-CalculatorControls $xml
    $rows = @(Get-ButtonRows $controls)
    if ($rows.Count -lt 2) { return $null }
    $lcdOuter = Get-LcdOuterBounds $xml $resultBounds $rows
    $frame = Get-FrameInnerBounds $xml $lcdOuter $rows
    if (-not $frame) { return $null }
    return [pscustomobject]@{ frame = $frame; lcd = $lcdOuter; rows = $rows }
}

function Find-CurrentPng([string]$CaptureDir, [string]$SlugKebab, [string]$Mode, [string]$Orientation) {
    # device-<slug>-<mode>-*-current.png 중 orientation에 맞는 PNG (가장 최신).
    $candidates = @(Get-ChildItem -LiteralPath $CaptureDir -Filter "device-$SlugKebab-$Mode-*-current.png" -ErrorAction SilentlyContinue)
    if ($candidates.Count -eq 0) { return $null }
    $matched = @()
    foreach ($f in $candidates) {
        $bmp = [System.Drawing.Bitmap]::FromFile($f.FullName)
        $isLandscape = $bmp.Width -gt $bmp.Height
        $bmp.Dispose()
        if ($Orientation -eq 'portrait' -and -not $isLandscape) { $matched += $f }
        elseif ($Orientation -eq 'landscape' -and $isLandscape) { $matched += $f }
    }
    if ($matched.Count -eq 0) { return $null }
    return ($matched | Sort-Object Name -Descending | Select-Object -First 1).FullName
}

function Crop-And-Save([string]$SrcPng, [object]$Bounds, [string]$DstPng) {
    $bmp = [System.Drawing.Bitmap]::FromFile($SrcPng)
    try {
        $x = [math]::Max(0, [int]$Bounds.Left)
        $y = [math]::Max(0, [int]$Bounds.Top)
        $w = [int]$Bounds.Width
        $h = [int]$Bounds.Height
        if ($x + $w -gt $bmp.Width)  { $w = $bmp.Width  - $x }
        if ($y + $h -gt $bmp.Height) { $h = $bmp.Height - $y }
        $rect = [System.Drawing.Rectangle]::new($x, $y, $w, $h)
        $cropped = $bmp.Clone($rect, $bmp.PixelFormat)
        try { $cropped.Save($DstPng, [System.Drawing.Imaging.ImageFormat]::Png) }
        finally { $cropped.Dispose() }
    }
    finally { $bmp.Dispose() }
}

function Resize-And-Save([string]$SrcPng, [int]$NewW, [int]$NewH, [string]$DstPng) {
    $bmp = [System.Drawing.Bitmap]::FromFile($SrcPng)
    try {
        $resized = New-Object System.Drawing.Bitmap $NewW, $NewH
        try {
            $g = [System.Drawing.Graphics]::FromImage($resized)
            try {
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.PixelOffsetMode   = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.SmoothingMode     = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.DrawImage($bmp, 0, 0, $NewW, $NewH)
            }
            finally { $g.Dispose() }
            $resized.Save($DstPng, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $resized.Dispose() }
    }
    finally { $bmp.Dispose() }
}

# 처리 대상 슬롯 목록.
$slots = @(
    @{ mode='basic'; orientation='portrait' },
    @{ mode='basic'; orientation='landscape' },
    @{ mode='sci';   orientation='portrait' },
    @{ mode='sci';   orientation='landscape' }
)

# 모든 evidence 캡처에서 슬러그 추출.
$slugSet = New-Object System.Collections.Generic.HashSet[string]
foreach ($f in (Get-ChildItem -LiteralPath $CaptureDir -Filter "device-*-current.png" -ErrorAction SilentlyContinue)) {
    if ($f.Name -match '^device-(.+?)-(basic|sci)-\d{6}-current\.png$') {
        [void]$slugSet.Add($matches[1])
    }
}

$report = New-Object System.Collections.Generic.List[object]
foreach ($slugKebab in ($slugSet | Sort-Object)) {
    $slugSnake = $slugKebab -replace '-','_'
    if ($Slug -and $slugSnake -ne $Slug -and $slugKebab -ne $Slug) { continue }
    foreach ($s in $slots) {
        if ($Mode -and $s.mode -ne $Mode) { continue }
        if ($Orientation -and $s.orientation -ne $Orientation) { continue }
        $slotKey = "$($s.mode)-$($s.orientation)"
        $baselineSlot = $baselineRatios.slots.$slotKey
        if (-not $baselineSlot) { continue }

        # baseline 계산기 영역 crop (한 번만 만들면 되지만 단순화 위해 슬롯당 한 번).
        $baselinePng  = Join-Path $baselineDir ([string]$baselineSlot.png)
        $baselineCrop = Join-Path $OutputDir "baseline-$slotKey-calconly.png"
        if (-not (Test-Path -LiteralPath $baselineCrop)) {
            Crop-And-Save $baselinePng $baselineSlot.framePx $baselineCrop
        }
        $baseW = [int]$baselineSlot.framePx.Width
        $baseH = [int]$baselineSlot.framePx.Height

        # current 측정.
        $currentBounds = Get-CurrentBounds $CaptureDir $slugKebab $s.mode $s.orientation
        if (-not $currentBounds) {
            $report.Add([pscustomobject]@{ slug=$slugSnake; mode=$s.mode; orientation=$s.orientation; status='skip-no-bounds' })
            continue
        }
        $currentPng = Find-CurrentPng $CaptureDir $slugKebab $s.mode $s.orientation
        if (-not $currentPng) {
            $report.Add([pscustomobject]@{ slug=$slugSnake; mode=$s.mode; orientation=$s.orientation; status='skip-no-png' })
            continue
        }

        $currentCrop = Join-Path $OutputDir "$slugKebab-$slotKey-current-calconly.png"
        Crop-And-Save $currentPng $currentBounds.frame $currentCrop

        $currentUpscaled = Join-Path $OutputDir "$slugKebab-$slotKey-current-upscaled.png"
        Resize-And-Save $currentCrop $baseW $baseH $currentUpscaled

        $report.Add([pscustomobject]@{
            slug = $slugSnake; mode = $s.mode; orientation = $s.orientation
            currentSize  = "$($currentBounds.frame.Width)x$($currentBounds.frame.Height)"
            baselineSize = "${baseW}x${baseH}"
            scaleX = [math]::Round($baseW / [double]$currentBounds.frame.Width, 4)
            scaleY = [math]::Round($baseH / [double]$currentBounds.frame.Height, 4)
            baselineCalc = (Split-Path -Leaf $baselineCrop)
            currentCalc  = (Split-Path -Leaf $currentCrop)
            currentUpscaled = (Split-Path -Leaf $currentUpscaled)
            status = 'ok'
        })
    }
}

Write-Host ""
Write-Host "출력 디렉터리: $OutputDir"
Write-Host ""
$report | Format-Table -AutoSize | Out-String | Write-Host
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $OutputDir 'manifest.json') -Encoding UTF8
Write-Host "Manifest: $(Join-Path $OutputDir 'manifest.json')"
