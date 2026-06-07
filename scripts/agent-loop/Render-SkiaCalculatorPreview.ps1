<#
.SYNOPSIS
    Skia 단일 renderer로 에뮬레이터 전 계산기 preview-scale PNG를 생성한다.

.DESCRIPTION
    Windows MAUI/WinUI preview를 쓰지 않는다. Android 화면으로 이식될 동일 renderer core
    (`CalculatorSkiaRenderer`)를 offscreen으로 호출해 evidence 폴더에 scale PNG만 둔다.

    파일명:
    `device-<slug>-<mode>-<orientation>-<HHmmss>-preview-scale.png`
#>
[CmdletBinding()]
param(
    [string]$EvidenceDir = "",
    [string]$LayoutSpecPath = "",
    [string]$BaselineCalcOnlyDir = "",
    [string[]]$Slugs = @(),
    [ValidateSet('', 'basic', 'sci')][string]$Mode = '',
    [ValidateSet('', 'portrait', 'landscape')][string]$Orientation = '',
    [string]$Seed = '999999999',
    [switch]$SkipBuild,
    [switch]$Clean,
    [switch]$AllowApproximatePreview
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if ([string]::IsNullOrWhiteSpace($EvidenceDir)) {
    $EvidenceDir = Join-Path $repoRoot ("docs\quality\ui-evidence\{0}" -f (Get-Date -Format 'yyyy-MM-dd'))
} elseif (-not [System.IO.Path]::IsPathRooted($EvidenceDir)) {
    $EvidenceDir = Join-Path $repoRoot $EvidenceDir
}

if ([string]::IsNullOrWhiteSpace($LayoutSpecPath)) {
    $LayoutSpecPath = Join-Path $repoRoot 'tests\ScientificCalculator.Mobile.Tests\Layout\LayoutSpecSnapshot.json'
} elseif (-not [System.IO.Path]::IsPathRooted($LayoutSpecPath)) {
    $LayoutSpecPath = Join-Path $repoRoot $LayoutSpecPath
}

if ([string]::IsNullOrWhiteSpace($BaselineCalcOnlyDir)) {
    $BaselineCalcOnlyDir = Join-Path $repoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\calconly'
} elseif (-not [System.IO.Path]::IsPathRooted($BaselineCalcOnlyDir)) {
    $BaselineCalcOnlyDir = Join-Path $repoRoot $BaselineCalcOnlyDir
}

if (-not (Test-Path -LiteralPath $LayoutSpecPath)) { throw "LayoutSpecSnapshot.json not found: $LayoutSpecPath" }
if (-not (Test-Path -LiteralPath $BaselineCalcOnlyDir)) { throw "baseline calconly directory not found: $BaselineCalcOnlyDir" }
New-Item -ItemType Directory -Path $EvidenceDir -Force | Out-Null

if (-not $AllowApproximatePreview -and -not $Clean) {
    throw @"
Skia preview 생성이 중단되었습니다.

현재 CalculatorSkiaRenderer는 Android 실제 화면에 연결된 단일 renderer가 아니라 1차 구조용 renderer입니다.
따라서 디자인/폰트/버튼 배열이 emulator baseline-scale과 달라 비교 증거로 사용할 수 없습니다.

비교 가능한 preview-scale을 만들려면 먼저 MainPage 계산기 본체를 SKCanvasView로 교체하고,
Android 화면과 offscreen PNG가 같은 CalculatorSkiaRenderer를 호출하게 만든 뒤 이 가드를 해제해야 합니다.
"@
}

function Convert-ToKebab([string]$Value) {
    return $Value -replace '_', '-'
}

function Get-StateParts([string]$State) {
    switch ($State) {
        'portraitBasic' { return [pscustomobject]@{ Mode='basic'; Orientation='portrait' } }
        'portraitSci' { return [pscustomobject]@{ Mode='sci'; Orientation='portrait' } }
        'landscapeBasic' { return [pscustomobject]@{ Mode='basic'; Orientation='landscape' } }
        'landscapeSci' { return [pscustomobject]@{ Mode='sci'; Orientation='landscape' } }
        default { throw "Unknown layout state: $State" }
    }
}

function Get-BaselineSize([string]$Mode, [string]$Orientation) {
    $path = Join-Path $BaselineCalcOnlyDir ("baseline-{0}-{1}-calconly.png" -f $Mode, $Orientation)
    if (-not (Test-Path -LiteralPath $path)) { throw "baseline calconly image not found: $path" }

    Add-Type -AssemblyName System.Drawing
    $image = [System.Drawing.Image]::FromFile($path)
    try {
        return [pscustomobject]@{ Width=$image.Width; Height=$image.Height; Path=$path }
    } finally {
        $image.Dispose()
    }
}

function Format-SeedDisplay([string]$Value) {
    $digitsOnly = $Value -replace '[^0-9-]', ''
    $parsed = 0L
    if ([long]::TryParse($digitsOnly, [ref]$parsed)) {
        return $parsed.ToString('N0', [System.Globalization.CultureInfo]::InvariantCulture)
    }

    return $Value
}

if ($Clean) {
    Get-ChildItem -LiteralPath $EvidenceDir -File -Filter 'device-*-preview-scale.png' -ErrorAction SilentlyContinue |
        Remove-Item -Force
    $manifestToRemove = Join-Path $EvidenceDir 'skia-preview-scale-manifest.json'
    if (Test-Path -LiteralPath $manifestToRemove) {
        Remove-Item -LiteralPath $manifestToRemove -Force
    }
}

$toolProject = Join-Path $repoRoot 'tools\SkiaCalculatorPreview\SkiaCalculatorPreview.csproj'
if (-not $SkipBuild) {
    dotnet build $toolProject /nr:false
    if ($LASTEXITCODE -ne 0) { throw "Skia preview renderer build failed." }
}

$spec = Get-Content -LiteralPath $LayoutSpecPath -Raw | ConvertFrom-Json
$rows = New-Object System.Collections.Generic.List[object]
$runTimestamp = Get-Date -Format 'HHmmss'
$invariant = [System.Globalization.CultureInfo]::InvariantCulture
$displayText = Format-SeedDisplay $Seed

foreach ($device in @($spec.devices)) {
    $slugSnake = [string]$device.slug
    if ($Slugs.Count -gt 0 -and $slugSnake -notin $Slugs -and (Convert-ToKebab $slugSnake) -notin $Slugs) {
        continue
    }

    foreach ($state in @($device.states)) {
        if ($state.unsupportedByPolicy) { continue }
        $parts = Get-StateParts ([string]$state.state)
        if ($Mode -and $parts.Mode -ne $Mode) { continue }
        if ($Orientation -and $parts.Orientation -ne $Orientation) { continue }
        if ($null -eq $state.viewportWidthDp -or $null -eq $state.viewportHeightDp) { continue }

        $slugKebab = Convert-ToKebab $slugSnake
        $prefix = "device-$slugKebab-$($parts.Mode)-$($parts.Orientation)"
        $scalePng = Join-Path $EvidenceDir "$prefix-$runTimestamp-preview-scale.png"
        Get-ChildItem -LiteralPath $EvidenceDir -File -Filter "$prefix-*-preview-scale.png" -ErrorAction SilentlyContinue |
            Remove-Item -Force

        $widthDp = [Convert]::ToString([double]$state.viewportWidthDp, $invariant)
        $heightDp = [Convert]::ToString([double]$state.viewportHeightDp, $invariant)
        $baselineSize = Get-BaselineSize $parts.Mode $parts.Orientation
        dotnet run --project $toolProject --no-build -- `
            --width $widthDp `
            --height $heightDp `
            --target-width ([string]$baselineSize.Width) `
            --target-height ([string]$baselineSize.Height) `
            --mode $parts.Mode `
            --orientation $parts.Orientation `
            --display $displayText `
            --expression $Seed `
            --output $scalePng | Out-Host
        if ($LASTEXITCODE -ne 0) {
            throw "Skia preview render failed: $prefix"
        }

        $scaleInfo = Get-Item -LiteralPath $scalePng
        $rows.Add([pscustomobject]@{
            slug = $slugSnake
            mode = $parts.Mode
            orientation = $parts.Orientation
            viewportDp = "$($state.viewportWidthDp)x$($state.viewportHeightDp)"
            targetPx = "$($baselineSize.Width)x$($baselineSize.Height)"
            scale = $scaleInfo.Name
            scaleBytes = $scaleInfo.Length
            status = 'ok'
        })
    }
}

$manifest = [pscustomobject]@{
    generated = (Get-Date).ToString('o')
    evidenceDir = (Resolve-Path -LiteralPath $EvidenceDir).Path
    renderer = 'SkiaSharp CalculatorSkiaRenderer offscreen PNG; Android SKCanvasView must use the same renderer before this becomes near-final pre-emulator evidence.'
    fileNamePattern = 'device-<slug>-<mode>-<orientation>-<HHmmss>-preview-scale.png'
    layoutSpec = (Resolve-Path -LiteralPath $LayoutSpecPath).Path
    baselineCalcOnlyDir = (Resolve-Path -LiteralPath $BaselineCalcOnlyDir).Path
    seed = $Seed
    displayText = $displayText
    items = $rows
}
$manifestPath = Join-Path $EvidenceDir 'skia-preview-scale-manifest.json'
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

Write-Host ''
Write-Host "Skia preview 출력 디렉터리: $EvidenceDir"
$rows | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "Manifest: $manifestPath"
