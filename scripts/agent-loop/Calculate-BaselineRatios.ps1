<#
.SYNOPSIS
    S22 Ultra baseline PNG/uidump 4쌍에서 디자인 "비율 메트릭"을 추출해 JSON으로 저장한다.

.DESCRIPTION
    `Compare-LayoutRatio.ps1`이 다른 기종 current 메트릭과 baseline 비율을 비교할 때
    참조하는 정적 파일을 만든다. baseline이 갱신될 때만(혹은 처음 한 번만) 실행하면 된다.

    비율 메트릭은 모두 무차원이며, density/해상도와 무관하게 동일 디자인이면 같은 값이 된다.
    이게 SSIM 픽셀 비교가 풀지 못한 "기종 간 동일 비율 디자인" 검증의 핵심 아이디어다.

    Analyze-AndroidDeviceMatrix.ps1의 핵심 함수들을 dot-source로 재사용하기 때문에
    측정 로직은 매트릭스 분석과 정확히 같다.

.PARAMETER BaselineDir
    baseline PNG/XML이 있는 폴더. 기본: docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25

.PARAMETER OutputJson
    저장 경로. 기본: <BaselineDir>/baseline-ratios.json

.PARAMETER Density
    baseline 캡처의 dpi. README에 따르면 S22 Ultra 실기기는 420dpi. 기본 420.

.EXAMPLE
    pwsh -NoProfile -File .\scripts\agent-loop\Calculate-BaselineRatios.ps1
#>
[CmdletBinding()]
param(
    [string]$BaselineDir,
    [string]$OutputPath,
    [int]$Density = 420
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $BaselineDir) {
    $BaselineDir = Join-Path $repoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25'
}
if (-not (Test-Path -LiteralPath $BaselineDir)) { throw "BaselineDir not found: $BaselineDir" }
if (-not $OutputPath) {
    $OutputPath = Join-Path $BaselineDir 'baseline-ratios.json'
}

# Analyze의 함수만 가져온다.
. (Join-Path $PSScriptRoot 'Analyze-AndroidDeviceMatrix.ps1') -AsLibrary

# baseline 4슬롯의 PNG/XML 매핑.
$slots = @(
    @{ mode = 'basic'; orientation = 'portrait';  png = 'main-basic-portrait.png';  xml = '_ui_main_basic_portrait.xml' }
    @{ mode = 'basic'; orientation = 'landscape'; png = 'main-basic-landscape.png'; xml = '_ui_main_basic_landscape.xml' }
    @{ mode = 'sci';   orientation = 'portrait';  png = 'main-sci-portrait.png';    xml = '_ui_main_sci_portrait.xml' }
    @{ mode = 'sci';   orientation = 'landscape'; png = 'main-sci-landscape.png';   xml = '_ui_main_sci_landscape.xml' }
)

function Add-RawDp([object]$Ratios, [object]$Metrics, [int]$Density) {
    # Analyze의 ConvertTo-RatioMetrics는 비율만 반환. baseline용으로는 원본 dp 값도 같이 저장.
    if (-not $Ratios) { return $null }
    $frame = $Metrics.frameInnerBounds
    $lcd   = $Metrics.lcdOuterBounds
    $Ratios['rawDp'] = [ordered]@{
        frameWidthDp  = [math]::Round([double]$frame.Width  * 160.0 / $Density, 3)
        frameHeightDp = [math]::Round([double]$frame.Height * 160.0 / $Density, 3)
        lcdWidthDp    = [math]::Round([double]$lcd.Width    * 160.0 / $Density, 3)
        lcdHeightDp   = [math]::Round([double]$lcd.Height   * 160.0 / $Density, 3)
        keyMinWidthDp = $Metrics.keyMinWidthDp
        keyMinHeightDp = $Metrics.keyMinHeightDp
        representativeColumnGapDp = $Metrics.representativeColumnGapDp
        representativeRowGapDp    = $Metrics.representativeRowGapDp
        lcdToFirstRowGapDp = $Metrics.lcdToFirstRowGapDp
        topAGapDp = $Metrics.topAGapDp
        bottomAGapDp = $Metrics.bottomAGapDp
        lcdDividerCenterYOverLcdHeight = $Ratios['lcdDividerCenterYOverLcdHeight']
        lcdResultInkTopOverLcdHeight = $Ratios['lcdResultInkTopOverLcdHeight']
        lcdResultInkBottomOverLcdHeight = $Ratios['lcdResultInkBottomOverLcdHeight']
        lcdResultInkCenterYOverLcdHeight = $Ratios['lcdResultInkCenterYOverLcdHeight']
        miniHistoryTopOverLcdHeight = $Ratios['miniHistoryTopOverLcdHeight']
        miniHistoryBottomOverLcdHeight = $Ratios['miniHistoryBottomOverLcdHeight']
    }
    return $Ratios
}

function Measure-BaselineSlot([string]$PngPath, [string]$XmlPath, [string]$Mode, [int]$Density) {
    if (-not (Test-Path -LiteralPath $PngPath)) { throw "Baseline PNG not found: $PngPath" }
    if (-not (Test-Path -LiteralPath $XmlPath)) { throw "Baseline XML not found: $XmlPath" }

    [xml]$xml = Get-Content $XmlPath -Raw -Encoding UTF8
    $resultBounds = Get-NodeBounds $xml ':id/Lcd_Result'
    $miniHistoryBounds = Get-NodeBounds $xml ':id/Lcd_MiniHistory'
    $buttons  = Get-KeyButtons $xml
    $controls = Get-CalculatorControls $xml
    $button   = Test-ButtonLayout $buttons $Density
    $gap      = Test-GapLayout $xml $resultBounds $controls $Density
    $lcd      = Test-LcdClipping $PngPath $resultBounds $Density

    return [ordered]@{
        lcdInkHeightRatio         = $lcd.inkHeightRatio
        keyMinWidthDp             = $button.minWidthDp
        keyMinHeightDp            = $button.minHeightDp
        representativeRowGapDp    = $gap.metrics.representativeRowGapDp
        representativeColumnGapDp = $gap.metrics.representativeColumnGapDp
        lcdToFirstRowGapDp        = $gap.metrics.lcdToFirstRowGapDp
        topAGapDp                 = $gap.metrics.topAGapDp
        bottomAGapDp              = $gap.metrics.bottomAGapDp
        lcdOuterBounds            = $gap.metrics.lcdOuterBounds
        lcdDividerBounds          = $gap.metrics.lcdDividerBounds
        frameInnerBounds          = $gap.metrics.frameInnerBounds
        resultBounds              = $resultBounds
        resultInkBounds           = $lcd.inkBounds
        miniHistoryBounds         = $miniHistoryBounds
    }
}

$result = [ordered]@{
    generated  = (Get-Date).ToString('o')
    source     = (Split-Path -Leaf $BaselineDir)
    density    = $Density
    slots      = [ordered]@{}
    thresholds = [ordered]@{
        PASS = 3.0
        WARN = 7.0
        FAIL = 7.0   # > FAIL 이면 FAIL.
    }
}

foreach ($slot in $slots) {
    $pngPath = Join-Path $BaselineDir $slot.png
    $xmlPath = Join-Path $BaselineDir $slot.xml
    Write-Host "측정: $($slot.mode)-$($slot.orientation) ($($slot.png))"
    $metrics = Measure-BaselineSlot $pngPath $xmlPath $slot.mode $Density
    $ratios  = ConvertTo-RatioMetrics $metrics $Density
    if (-not $ratios) {
        Write-Warning "  → frame/lcd bounds 부족, skip"
        continue
    }
    Add-RawDp $ratios $metrics $Density | Out-Null
    # 계산기 영역 crop/upscale에 쓰는 픽셀 좌표도 같이 저장.
    $ratios['framePx'] = $metrics.frameInnerBounds
    $ratios['lcdOuterPx'] = $metrics.lcdOuterBounds
    $ratios['png'] = $slot.png
    $ratios['xml'] = $slot.xml
    $result.slots["$($slot.mode)-$($slot.orientation)"] = $ratios
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
Write-Host ""
Write-Host "저장: $OutputPath"
