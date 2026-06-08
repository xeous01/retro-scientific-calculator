<#
.SYNOPSIS
    baseline 계산기 기준 이미지와 emulator scale 비교 이미지를 생성한다.

.DESCRIPTION
    baseline 원본 전체화면 PNG에서 계산기 영역만 자른 고정 기준 이미지는 baseline 폴더의
    `calconly/` 아래에 생성한다. 날짜별 evidence 폴더에는 runlog가 참조하는 emulator PNG에서
    계산기 영역을 잘라 baseline 계산기 크기로 바로 scale한 `*-scale.png`만 생성한다.

    `upscale-pairs/`, `*-current-calconly.png`, `*-current-upscaled.png`는 더 이상 새로 만들지 않는다.

.PARAMETER EvidenceDir
    매트릭스 evidence 디렉터리(current PNG + uidump + runlog 위치).

.PARAMETER BaselineRatiosJson
    baseline-ratios.json 경로. baseline의 framePx 좌표 포함.

.PARAMETER RunlogPath
    matrix runlog 경로. 기본: <EvidenceDir>/android-device-matrix-runlog.json

.PARAMETER Slug
    처리할 슬러그(생략 시 runlog의 전체).

.PARAMETER Mode
    'basic' / 'sci'(생략 시 둘 다).

.PARAMETER Orientation
    'portrait' / 'landscape'(생략 시 둘 다).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][Alias('EvidenceDir')][string]$CaptureDir,
    [string]$BaselineRatiosJson,
    [string]$RunlogPath,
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
if (-not $RunlogPath) {
    $RunlogPath = Join-Path $CaptureDir 'android-device-matrix-runlog.json'
}
if ($OutputDir) {
    Write-Host "WARNING: -OutputDir is deprecated. scale PNG는 evidence root에만 생성된다: $CaptureDir"
}
if (-not (Test-Path -LiteralPath $CaptureDir)) { throw "EvidenceDir not found: $CaptureDir" }
if (-not (Test-Path -LiteralPath $BaselineRatiosJson)) { throw "Baseline ratios not found: $BaselineRatiosJson" }
if (-not (Test-Path -LiteralPath $RunlogPath)) { throw "Runlog not found: $RunlogPath" }

Add-Type -AssemblyName System.Drawing

$captureDirResolved = (Resolve-Path -LiteralPath $CaptureDir).Path
$baselineRatiosPathResolved = (Resolve-Path -LiteralPath $BaselineRatiosJson).Path
$baselineRatios = Get-Content $baselineRatiosPathResolved -Raw | ConvertFrom-Json
$baselineDir = Split-Path -Parent $baselineRatiosPathResolved
$baselineCalcDir = Join-Path $baselineDir 'calconly'
New-Item -ItemType Directory -Path $baselineCalcDir -Force | Out-Null

function Convert-ToRelativePath([string]$BaseDir, [string]$TargetPath) {
    $baseUri = [System.Uri]::new((Resolve-Path -LiteralPath $BaseDir).Path + [System.IO.Path]::DirectorySeparatorChar)
    $targetUri = [System.Uri]::new((Resolve-Path -LiteralPath $TargetPath).Path)
    return [System.Uri]::UnescapeDataString($baseUri.MakeRelativeUri($targetUri).ToString()).Replace('/', [System.IO.Path]::DirectorySeparatorChar)
}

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

function Crop-To-Bitmap([string]$SrcPng, [object]$Bounds) {
    $bmp = [System.Drawing.Bitmap]::FromFile($SrcPng)
    try {
        $x = [math]::Max(0, [int]$Bounds.Left)
        $y = [math]::Max(0, [int]$Bounds.Top)
        $w = [int]$Bounds.Width
        $h = [int]$Bounds.Height
        if ($x + $w -gt $bmp.Width) { $w = $bmp.Width - $x }
        if ($y + $h -gt $bmp.Height) { $h = $bmp.Height - $y }
        if ($w -le 0 -or $h -le 0) { throw "Invalid crop bounds for $SrcPng" }
        $rect = [System.Drawing.Rectangle]::new($x, $y, $w, $h)
        return $bmp.Clone($rect, $bmp.PixelFormat)
    }
    finally { $bmp.Dispose() }
}

function Crop-And-Save([string]$SrcPng, [object]$Bounds, [string]$DstPng) {
    $cropped = Crop-To-Bitmap $SrcPng $Bounds
    try { $cropped.Save($DstPng, [System.Drawing.Imaging.ImageFormat]::Png) }
    finally { $cropped.Dispose() }
}

function Crop-Resize-And-Save([string]$SrcPng, [object]$Bounds, [int]$NewW, [int]$NewH, [string]$DstPng) {
    $cropped = Crop-To-Bitmap $SrcPng $Bounds
    try {
        $resized = [System.Drawing.Bitmap]::new($NewW, $NewH)
        try {
            $g = [System.Drawing.Graphics]::FromImage($resized)
            try {
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.DrawImage($cropped, 0, 0, $NewW, $NewH)
            }
            finally { $g.Dispose() }
            $resized.Save($DstPng, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $resized.Dispose() }
    }
    finally { $cropped.Dispose() }
}

function New-BaselineScaleFileName([string]$CurrentPng, [string]$Orientation) {
    $name = Split-Path -Leaf $CurrentPng
    if ($name -match '^(device-.+?-(basic|sci)-(portrait|landscape))-(\d{6})\.png$') {
        return "$($matches[1])-$($matches[4])-scale.png"
    }
    if ($name -match '^(device-.+?-(basic|sci))-(\d{6})-current\.png$') {
        return "$($matches[1])-$Orientation-$($matches[3])-scale.png"
    }
    $stem = [System.IO.Path]::GetFileNameWithoutExtension($name)
    $stem = $stem -replace '-current$',''
    return "$stem-$Orientation-scale.png"
}

function Get-ImageOrientation([string]$PngPath) {
    $image = [System.Drawing.Image]::FromFile($PngPath)
    try {
        if ($image.Width -gt $image.Height) { return 'landscape' }
        return 'portrait'
    }
    finally {
        $image.Dispose()
    }
}

function Resolve-SourcePng([string]$CaptureDir, [string]$RequestedPng, [string]$SlugKebab, [string]$Mode, [string]$Orientation) {
    if ($RequestedPng -and (Test-Path -LiteralPath $RequestedPng)) {
        return $RequestedPng
    }

    $prefix = "device-$SlugKebab-$Mode"
    $candidates = @(
        Get-ChildItem -LiteralPath $CaptureDir -File -Filter "$prefix-*-current.png" -ErrorAction SilentlyContinue
    ) |
        Where-Object { (Get-ImageOrientation $_.FullName) -eq $Orientation } |
        Sort-Object LastWriteTime -Descending
    if ($candidates.Count -gt 0) {
        return $candidates[0].FullName
    }

    return $null
}

function Get-FinalCaptureRows([string]$RunlogPath) {
    $runlog = Get-Content $RunlogPath -Raw | ConvertFrom-Json
    $rows = New-Object System.Collections.Generic.List[object]
    foreach ($r in @($runlog.results)) {
        if ($r.status -ne 'ok') { continue }
        $slugSnake = [string]$r.slug
        if (-not $slugSnake) { continue }
        $slugKebab = $slugSnake -replace '_','-'
        $map = @(
            @{ prop='portraitBasic'; mode='basic'; orientation='portrait' },
            @{ prop='portraitSci'; mode='sci'; orientation='portrait' },
            @{ prop='landscapeBasic'; mode='basic'; orientation='landscape' },
            @{ prop='landscapeSci'; mode='sci'; orientation='landscape' }
        )
        foreach ($m in $map) {
            $path = [string]$r.($m.prop)
            if (-not $path) { continue }
            $rows.Add([pscustomobject]@{
                slugSnake = $slugSnake
                slugKebab = $slugKebab
                mode = $m.mode
                orientation = $m.orientation
                png = $path
            })
        }
    }
    return $rows
}

$report = New-Object System.Collections.Generic.List[object]
$rows = Get-FinalCaptureRows $RunlogPath
foreach ($row in $rows) {
    if ($Slug -and $row.slugSnake -ne $Slug -and $row.slugKebab -ne $Slug) { continue }
    if ($Mode -and $row.mode -ne $Mode) { continue }
    if ($Orientation -and $row.orientation -ne $Orientation) { continue }

    $slotKey = "$($row.mode)-$($row.orientation)"
    $baselineSlot = $baselineRatios.slots.$slotKey
    if (-not $baselineSlot) { continue }

    $sourcePng = Resolve-SourcePng $captureDirResolved $row.png $row.slugKebab $row.mode $row.orientation
    if (-not $sourcePng) {
        $report.Add([pscustomobject]@{ slug=$row.slugSnake; mode=$row.mode; orientation=$row.orientation; status='skip-no-png'; sourcePng=$row.png })
        continue
    }

    $baselinePng = Join-Path $baselineDir ([string]$baselineSlot.png)
    $baselineCalc = Join-Path $baselineCalcDir "baseline-$slotKey-calconly.png"
    if (-not (Test-Path -LiteralPath $baselineCalc)) {
        Crop-And-Save $baselinePng $baselineSlot.framePx $baselineCalc
    }
    $baseW = [int]$baselineSlot.framePx.Width
    $baseH = [int]$baselineSlot.framePx.Height

    $currentBounds = Get-CurrentBounds $captureDirResolved $row.slugKebab $row.mode $row.orientation
    if (-not $currentBounds) {
        $report.Add([pscustomobject]@{ slug=$row.slugSnake; mode=$row.mode; orientation=$row.orientation; status='skip-no-bounds'; sourcePng=(Split-Path -Leaf $sourcePng) })
        continue
    }

    $baselineScaleName = New-BaselineScaleFileName $sourcePng $row.orientation
    $baselineScalePath = Join-Path $captureDirResolved $baselineScaleName
    Crop-Resize-And-Save $sourcePng $currentBounds.frame $baseW $baseH $baselineScalePath

    $report.Add([pscustomobject]@{
        slug = $row.slugSnake
        mode = $row.mode
        orientation = $row.orientation
        currentSize = "$($currentBounds.frame.Width)x$($currentBounds.frame.Height)"
        baselineSize = "${baseW}x${baseH}"
        scaleX = [math]::Round($baseW / [double]$currentBounds.frame.Width, 4)
        scaleY = [math]::Round($baseH / [double]$currentBounds.frame.Height, 4)
        sourcePng = (Split-Path -Leaf $sourcePng)
        baselineCalconly = Convert-ToRelativePath $captureDirResolved $baselineCalc
        currentBaselineScale = (Split-Path -Leaf $baselineScalePath)
        status = 'ok'
    })
}

$manifestPath = Join-Path $captureDirResolved 'baseline-scale-manifest.json'
$manifest = [pscustomobject]@{
    generated = (Get-Date).ToString('o')
    baselineRatios = Convert-ToRelativePath $captureDirResolved $baselineRatiosPathResolved
    baselineCalconlyDir = Convert-ToRelativePath $captureDirResolved $baselineCalcDir
    evidenceDir = $captureDirResolved
    items = $report
}

Write-Host ''
Write-Host "baseline calconly 디렉터리: $baselineCalcDir"
Write-Host "scale 출력 디렉터리: $captureDirResolved"
Write-Host ''
$report | Format-Table -AutoSize | Out-String | Write-Host
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
Write-Host "Manifest: $manifestPath"
