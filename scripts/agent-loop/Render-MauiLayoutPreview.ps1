<#
.SYNOPSIS
    에뮬레이터 없이 실제 MAUI/WinUI 화면 트리를 PNG로 캡처한다.

.DESCRIPTION
    Android 픽셀 증거를 대체하지 않는다. 현재 코드의 XAML/MAUI 화면 트리를 Windows MAUI로 띄워
    기기별 viewport dp에 맞춘 preview PNG를 evidence root에 만든다.

    출력은 실제 evidence PNG 바로 옆에서 비교하기 쉽도록 `device-...` 접두사를 유지한다.
    - `device-<slug>-<mode>-<orientation>-<HHmmss>-preview-scale.png`: 계산기 영역만 잘라 S22 calconly 크기로 resize

    Windows MAUI 원본 preview는 crop/scale 계산을 위한 임시 파일로만 만들고 기본적으로 삭제한다.

    `-Clean`은 이 스크립트의 출력 suffix만 삭제한다. 실제 matrix current PNG는 삭제하지 않는다.
#>
[CmdletBinding()]
param(
    [string]$EvidenceDir = "",
    [string]$LayoutSpecPath = "",
    [string]$BaselineCalcOnlyDir = "",
    [string[]]$Slugs = @(),
    [ValidateSet('', 'basic', 'sci')][string]$Mode = '',
    [ValidateSet('', 'portrait', 'landscape')][string]$Orientation = '',
    [string]$Seed = '1234567890',
    [switch]$SkipBuild,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'

Write-Warning "Render-MauiLayoutPreview.ps1는 폐기된 Windows MAUI preview 경로입니다. Skia 단일 renderer preview로 위임합니다."
$skiaScript = Join-Path $PSScriptRoot 'Render-SkiaCalculatorPreview.ps1'
$forward = @{}
foreach ($key in $PSBoundParameters.Keys) {
    if ($key -eq 'BaselineCalcOnlyDir') {
        continue
    }

    $forward[$key] = $PSBoundParameters[$key]
}
& $skiaScript @forward
exit $LASTEXITCODE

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

Add-Type -AssemblyName System.Drawing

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
    $image = [System.Drawing.Image]::FromFile($path)
    try {
        return [pscustomobject]@{ Width=$image.Width; Height=$image.Height; Path=$path }
    } finally {
        $image.Dispose()
    }
}

function Get-VisibleContentBounds([string]$PngPath) {
    $bitmap = [System.Drawing.Bitmap]::FromFile($PngPath)
    try {
        $minX = $bitmap.Width
        $minY = $bitmap.Height
        $maxX = -1
        $maxY = -1

        for ($y = 0; $y -lt $bitmap.Height; $y++) {
            for ($x = 0; $x -lt $bitmap.Width; $x++) {
                $c = $bitmap.GetPixel($x, $y)
                $isBlack = $c.A -gt 0 -and $c.R -lt 8 -and $c.G -lt 8 -and $c.B -lt 8
                $isTransparent = $c.A -eq 0
                if (-not $isBlack -and -not $isTransparent) {
                    if ($x -lt $minX) { $minX = $x }
                    if ($y -lt $minY) { $minY = $y }
                    if ($x -gt $maxX) { $maxX = $x }
                    if ($y -gt $maxY) { $maxY = $y }
                }
            }
        }

        if ($maxX -lt $minX -or $maxY -lt $minY) {
            throw "visible content bounds not found: $PngPath"
        }

        return [System.Drawing.Rectangle]::new($minX, $minY, ($maxX - $minX + 1), ($maxY - $minY + 1))
    } finally {
        $bitmap.Dispose()
    }
}

function Save-CroppedScale([string]$SourcePng, [string]$TargetPng, [int]$Width, [int]$Height) {
    $source = [System.Drawing.Bitmap]::FromFile($SourcePng)
    try {
        $bounds = Get-VisibleContentBounds $SourcePng
        $cropped = $source.Clone($bounds, $source.PixelFormat)
        try {
            $resized = [System.Drawing.Bitmap]::new($Width, $Height)
            try {
                $g = [System.Drawing.Graphics]::FromImage($resized)
                try {
                    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                    $g.DrawImage($cropped, 0, 0, $Width, $Height)
                } finally {
                    $g.Dispose()
                }
                $resized.Save($TargetPng, [System.Drawing.Imaging.ImageFormat]::Png)
            } finally {
                $resized.Dispose()
            }
        } finally {
            $cropped.Dispose()
        }
    } finally {
        $source.Dispose()
    }
}

if ($Clean) {
    Get-ChildItem -LiteralPath $EvidenceDir -File -Filter 'device-*-preview*.png' -ErrorAction SilentlyContinue |
        Remove-Item -Force
    $manifestToRemove = Join-Path $EvidenceDir 'preview-scale-manifest.json'
    if (Test-Path -LiteralPath $manifestToRemove) {
        Remove-Item -LiteralPath $manifestToRemove -Force
    }
    $oldManifestToRemove = Join-Path $EvidenceDir 'maui-preview-manifest.json'
    if (Test-Path -LiteralPath $oldManifestToRemove) {
        Remove-Item -LiteralPath $oldManifestToRemove -Force
    }
}

$projectPath = Join-Path $repoRoot 'src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj'
$framework = 'net9.0-windows10.0.19041.0'
if (-not $SkipBuild) {
    dotnet build $projectPath -f $framework /nr:false
    if ($LASTEXITCODE -ne 0) { throw "Windows MAUI preview build failed." }
}

$spec = Get-Content -LiteralPath $LayoutSpecPath -Raw | ConvertFrom-Json
$rows = New-Object System.Collections.Generic.List[object]
$runTimestamp = Get-Date -Format 'HHmmss'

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

        $slugKebab = Convert-ToKebab $slugSnake
        $prefix = "device-$slugKebab-$($parts.Mode)-$($parts.Orientation)"
        $previewPng = Join-Path $EvidenceDir "$prefix-preview.tmp.png"
        $scalePng = Join-Path $EvidenceDir "$prefix-$runTimestamp-preview-scale.png"
        $errorPath = Join-Path $EvidenceDir "$prefix-preview-error.txt"
        $oldPreviewPng = Join-Path $EvidenceDir "$prefix-preview.png"
        Get-ChildItem -LiteralPath $EvidenceDir -File -Filter "$prefix-*-preview-scale.png" -ErrorAction SilentlyContinue |
            Remove-Item -Force
        $oldMauiPreviewPng = Join-Path $EvidenceDir "$prefix-maui-preview.png"
        $oldMauiPreviewTmp = Join-Path $EvidenceDir "$prefix-maui-preview.tmp.png"
        Get-ChildItem -LiteralPath $EvidenceDir -File -Filter "$prefix-*-maui-preview-scale.png" -ErrorAction SilentlyContinue |
            Remove-Item -Force
        Remove-Item -LiteralPath $previewPng,$oldPreviewPng,$oldMauiPreviewPng,$oldMauiPreviewTmp,$errorPath -Force -ErrorAction SilentlyContinue

        $env:RETROSCICALC_PREVIEW_CAPTURE = '1'
        $env:RETROSCICALC_PREVIEW_WIDTH_DP = [string]$state.viewportWidthDp
        $env:RETROSCICALC_PREVIEW_HEIGHT_DP = [string]$state.viewportHeightDp
        $env:RETROSCICALC_PREVIEW_MODE = $parts.Mode
        $env:RETROSCICALC_PREVIEW_ORIENTATION = $parts.Orientation
        $env:RETROSCICALC_PREVIEW_SEED = $Seed
        $env:RETROSCICALC_PREVIEW_OUTPUT = $previewPng
        $env:RETROSCICALC_PREVIEW_ERROR_PATH = $errorPath

        dotnet run --project $projectPath -f $framework --no-build | Out-Host
        if ($LASTEXITCODE -ne 0) {
            throw "Windows MAUI preview run failed: $prefix"
        }
        if (-not (Test-Path -LiteralPath $previewPng)) {
            $errorText = if (Test-Path -LiteralPath $errorPath) { Get-Content -LiteralPath $errorPath -Raw } else { '' }
            throw "preview PNG not created: $previewPng`n$errorText"
        }

        $baseline = Get-BaselineSize $parts.Mode $parts.Orientation
        Save-CroppedScale $previewPng $scalePng $baseline.Width $baseline.Height
        Remove-Item -LiteralPath $previewPng -Force -ErrorAction SilentlyContinue

        $scaleInfo = Get-Item -LiteralPath $scalePng
        $rows.Add([pscustomobject]@{
            slug = $slugSnake
            mode = $parts.Mode
            orientation = $parts.Orientation
            viewportDp = "$($state.viewportWidthDp)x$($state.viewportHeightDp)"
            scale = $scaleInfo.Name
            scaleBytes = $scaleInfo.Length
            status = 'ok'
        })
    }
}

$env:RETROSCICALC_PREVIEW_CAPTURE = $null
$env:RETROSCICALC_PREVIEW_WIDTH_DP = $null
$env:RETROSCICALC_PREVIEW_HEIGHT_DP = $null
$env:RETROSCICALC_PREVIEW_MODE = $null
$env:RETROSCICALC_PREVIEW_ORIENTATION = $null
$env:RETROSCICALC_PREVIEW_SEED = $null
$env:RETROSCICALC_PREVIEW_OUTPUT = $null
$env:RETROSCICALC_PREVIEW_ERROR_PATH = $null

$manifest = [pscustomobject]@{
    generated = (Get-Date).ToString('o')
    evidenceDir = (Resolve-Path -LiteralPath $EvidenceDir).Path
    renderer = 'Windows MAUI RenderTargetBitmap temporary capture -> calculator-area baseline-size scale PNG; Android pixel evidence is still emulator/device capture.'
    fileNamePattern = 'device-<slug>-<mode>-<orientation>-<HHmmss>-preview-scale.png'
    layoutSpec = (Resolve-Path -LiteralPath $LayoutSpecPath).Path
    baselineCalcOnlyDir = (Resolve-Path -LiteralPath $BaselineCalcOnlyDir).Path
    items = $rows
}
$manifestPath = Join-Path $EvidenceDir 'preview-scale-manifest.json'
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

Write-Host ''
Write-Host "MAUI preview 출력 디렉터리: $EvidenceDir"
$rows | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "Manifest: $manifestPath"
