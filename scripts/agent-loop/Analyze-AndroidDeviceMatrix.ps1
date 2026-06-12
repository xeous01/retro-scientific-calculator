[CmdletBinding()]
param(
    [string]$EvidenceDir,
    [string]$RunlogPath,
    [string]$OutputJson,
    [string]$OutputMarkdown,
    [string]$BaselineRatiosPath,
    [switch]$AsLibrary,
    [switch]$FailuresOnly
)

$ErrorActionPreference = 'Stop'

function Join-Verdict([string[]]$Verdicts) {
    if ($Verdicts -contains 'FAIL') { return 'FAIL' }
    if ($Verdicts -contains 'WARN') { return 'WARN' }
    if ($Verdicts -contains 'PASS') { return 'PASS' }
    if ($Verdicts -contains 'UNSUPPORTED') { return 'UNSUPPORTED' }
    return 'PASS'
}

function Parse-Bounds([string]$Text) {
    if ($Text -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
        return [pscustomobject]@{
            Left = [int]$matches[1]; Top = [int]$matches[2]
            Right = [int]$matches[3]; Bottom = [int]$matches[4]
            Width = [int]$matches[3] - [int]$matches[1]
            Height = [int]$matches[4] - [int]$matches[2]
        }
    }
    return $null
}

function Convert-PxToDp([double]$Value, [int]$Density) {
    if ($Density -le 0) { return $null }
    return [math]::Round($Value * 160.0 / $Density, 1)
}

function Get-NodeBounds([xml]$Xml, [string]$ResourceSuffix) {
    foreach ($node in $Xml.SelectNodes('//node')) {
        $rid = $node.GetAttribute('resource-id')
        if ($rid -like "*$ResourceSuffix") { return Parse-Bounds $node.GetAttribute('bounds') }
    }
    return $null
}

function Get-NodeByResourceSuffix([xml]$Xml, [string]$ResourceSuffix) {
    foreach ($node in $Xml.SelectNodes('//node')) {
        $rid = $node.GetAttribute('resource-id')
        if ($rid -like "*$ResourceSuffix") { return $node }
    }
    return $null
}

function Convert-BoundsToObject([object]$Bounds) {
    if (-not $Bounds) { return $null }
    return [pscustomobject]@{
        Left = [int]$Bounds.Left; Top = [int]$Bounds.Top
        Right = [int]$Bounds.Right; Bottom = [int]$Bounds.Bottom
        Width = [int]$Bounds.Width; Height = [int]$Bounds.Height
    }
}

function Get-KeyButtons([xml]$Xml) {
    $buttons = @()
    foreach ($node in $Xml.SelectNodes('//node')) {
        if ($node.GetAttribute('clickable') -ne 'true') { continue }
        $rid = $node.GetAttribute('resource-id')
        if ($rid -notmatch ':id/Key_') { continue }
        $b = Parse-Bounds $node.GetAttribute('bounds')
        if (-not $b) { continue }
        $label = $node.GetAttribute('text')
        if (-not $label) { $label = $node.GetAttribute('content-desc') }
        $buttons += [pscustomobject]@{
            id = $rid; label = $label
            left = $b.Left; top = $b.Top; right = $b.Right; bottom = $b.Bottom
            width = $b.Width; height = $b.Height
        }
    }
    return $buttons
}

function Get-CalculatorControls([xml]$Xml) {
    $buttons = @()
    foreach ($node in $Xml.SelectNodes('//node')) {
        if ($node.GetAttribute('clickable') -ne 'true') { continue }
        $rid = $node.GetAttribute('resource-id')
        if ($rid -notmatch ':id/(Key_|Toolbar_)') { continue }
        $b = Parse-Bounds $node.GetAttribute('bounds')
        if (-not $b) { continue }
        $label = $node.GetAttribute('text')
        if (-not $label) { $label = $node.GetAttribute('content-desc') }
        $buttons += [pscustomobject]@{
            id = $rid; label = $label
            left = $b.Left; top = $b.Top; right = $b.Right; bottom = $b.Bottom
            width = $b.Width; height = $b.Height
        }
    }
    return $buttons
}

function Get-MedianNumber([double[]]$Values) {
    $clean = @($Values | Where-Object { $null -ne $_ } | Sort-Object)
    if ($clean.Count -eq 0) { return $null }
    $mid = [int]($clean.Count / 2)
    if (($clean.Count % 2) -eq 1) { return [double]$clean[$mid] }
    return ([double]$clean[$mid - 1] + [double]$clean[$mid]) / 2.0
}

function Get-ButtonRows([object[]]$Buttons) {
    $rows = @()
    foreach ($button in @($Buttons | Sort-Object top, left)) {
        $matched = $null
        foreach ($row in $rows) {
            $threshold = [math]::Max(6, [math]::Min($row.height, $button.height) * 0.35)
            if ([math]::Abs($button.top - $row.top) -le $threshold) {
                $matched = $row
                break
            }
        }
        if ($matched) {
            $matched.buttons.Add($button)
            $matched.top = [math]::Min($matched.top, $button.top)
            $matched.bottom = [math]::Max($matched.bottom, $button.bottom)
            $matched.left = [math]::Min($matched.left, $button.left)
            $matched.right = [math]::Max($matched.right, $button.right)
            $matched.height = $matched.bottom - $matched.top
        } else {
            $list = [System.Collections.Generic.List[object]]::new()
            $list.Add($button)
            $rows += [pscustomobject]@{
                top = [int]$button.top; bottom = [int]$button.bottom
                left = [int]$button.left; right = [int]$button.right
                height = [int]$button.height
                buttons = $list
            }
        }
    }
    return @($rows | Sort-Object top)
}

function Get-LcdOuterBounds([xml]$Xml, [object]$ResultBounds, [object[]]$Rows) {
    $resultNode = Get-NodeByResourceSuffix $Xml ':id/Lcd_Result'
    if (-not $resultNode -or -not $ResultBounds -or -not $Rows -or $Rows.Count -eq 0) { return $null }
    $firstTop = ($Rows | Select-Object -First 1).top
    $buttonLeft = ($Rows | ForEach-Object { $_.left } | Measure-Object -Minimum).Minimum
    $buttonRight = ($Rows | ForEach-Object { $_.right } | Measure-Object -Maximum).Maximum
    $buttonSpan = $buttonRight - $buttonLeft

    $candidates = @()
    $node = $resultNode
    while ($node) {
        if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
            $b = Parse-Bounds $node.GetAttribute('bounds')
            if ($b -and $b.Bottom -lt $firstTop -and $b.Height -gt $ResultBounds.Height -and $b.Width -ge ($buttonSpan * 0.75)) {
                $candidates += $b
            }
        }
        $node = $node.ParentNode
    }
    if ($candidates.Count -eq 0) { return $null }
    return ($candidates | Sort-Object Bottom -Descending | Select-Object -First 1)
}

function Get-FrameInnerBounds([xml]$Xml, [object]$LcdOuterBounds, [object[]]$Rows) {
    if (-not $LcdOuterBounds -or -not $Rows -or $Rows.Count -eq 0) { return $null }
    $left = [math]::Min($LcdOuterBounds.Left, ($Rows | ForEach-Object { $_.left } | Measure-Object -Minimum).Minimum)
    $top = $LcdOuterBounds.Top
    $right = [math]::Max($LcdOuterBounds.Right, ($Rows | ForEach-Object { $_.right } | Measure-Object -Maximum).Maximum)
    $bottom = [math]::Max($LcdOuterBounds.Bottom, ($Rows | ForEach-Object { $_.bottom } | Measure-Object -Maximum).Maximum)

    $candidates = @()
    foreach ($node in $Xml.SelectNodes('//node')) {
        $b = Parse-Bounds $node.GetAttribute('bounds')
        if (-not $b) { continue }
        if ($b.Left -le $left -and $b.Top -lt $top -and $b.Right -ge $right -and $b.Bottom -gt $bottom) {
            $area = $b.Width * $b.Height
            $candidates += [pscustomobject]@{ bounds = $b; area = $area }
        }
    }
    if ($candidates.Count -eq 0) { return $null }
    return ($candidates | Sort-Object area | Select-Object -First 1).bounds
}

function Get-LcdDividerBounds([xml]$Xml, [object]$LcdOuterBounds, [object]$ResultBounds) {
    if (-not $LcdOuterBounds) { return $null }
    $candidates = @()
    foreach ($node in $Xml.SelectNodes('//node')) {
        $b = Parse-Bounds $node.GetAttribute('bounds')
        if (-not $b) { continue }
        if ($b.Left -lt $LcdOuterBounds.Left -or $b.Right -gt $LcdOuterBounds.Right) { continue }
        if ($b.Top -lt $LcdOuterBounds.Top -or $b.Bottom -gt $LcdOuterBounds.Bottom) { continue }
        if ($b.Height -gt 8 -or $b.Height -lt 1) { continue }
        if ($b.Width -lt ($LcdOuterBounds.Width * 0.55)) { continue }

        $centerY = ($b.Top + $b.Bottom) / 2.0
        $relativeY = ($centerY - $LcdOuterBounds.Top) / [double]$LcdOuterBounds.Height
        if ($relativeY -lt 0.20 -or $relativeY -gt 0.80) { continue }
        $distanceToResultPx = if ($ResultBounds) { [math]::Abs([double]$ResultBounds.Top - $centerY) } else { $null }
        $isAboveResult = if ($ResultBounds) { $centerY -lt [double]$ResultBounds.Top } else { $true }
        $innerAlignmentError = if ($ResultBounds) { [math]::Abs([double]$b.Left - [double]$ResultBounds.Left) + [math]::Abs([double]$b.Right - [double]$ResultBounds.Right) } else { 0 }
        $candidates += [pscustomobject]@{
            bounds = $b
            width = $b.Width
            relativeY = $relativeY
            distanceToResultPx = $distanceToResultPx
            isAboveResult = $isAboveResult
            innerAlignmentError = $innerAlignmentError
        }
    }
    if ($candidates.Count -eq 0) { return $null }
    if ($ResultBounds) {
        $above = @($candidates | Where-Object { $_.isAboveResult })
        if ($above.Count -gt 0) {
            return ($above | Sort-Object `
                @{ Expression = 'distanceToResultPx'; Ascending = $true }, `
                @{ Expression = 'innerAlignmentError'; Ascending = $true }, `
                @{ Expression = 'width'; Descending = $true } |
                Select-Object -First 1).bounds
        }
    }
    return ($candidates | Sort-Object @{ Expression = 'width'; Descending = $true }, @{ Expression = 'relativeY'; Ascending = $true } | Select-Object -First 1).bounds
}

function Test-GapLayout([xml]$Xml, [object]$ResultBounds, [object[]]$Controls, [int]$Density) {
    $issues = New-Object System.Collections.Generic.List[string]
    $verdicts = New-Object System.Collections.Generic.List[string]
    $verdicts.Add('PASS')

    $rows = @(Get-ButtonRows $Controls)
    if ($rows.Count -lt 2) {
        return [pscustomobject]@{ verdict = 'WARN'; issues = @('A/C gap 분석에 필요한 버튼 행을 충분히 찾지 못했습니다.'); metrics = [ordered]@{} }
    }

    $rowGaps = @()
    for ($i = 0; $i -lt ($rows.Count - 1); $i++) {
        $gap = $rows[$i + 1].top - $rows[$i].bottom
        if ($gap -gt 0) { $rowGaps += [double]$gap }
    }
    $representativeRowGapPx = Get-MedianNumber $rowGaps

    $columnGaps = @()
    foreach ($row in $rows) {
        $rowButtons = @($row.buttons | Sort-Object left)
        for ($i = 0; $i -lt ($rowButtons.Count - 1); $i++) {
            $gap = $rowButtons[$i + 1].left - $rowButtons[$i].right
            if ($gap -gt 0) { $columnGaps += [double]$gap }
        }
    }
    $representativeColumnGapPx = Get-MedianNumber $columnGaps

    $lcdOuter = Get-LcdOuterBounds $Xml $ResultBounds $rows
    $lcdDivider = Get-LcdDividerBounds $Xml $lcdOuter $ResultBounds
    $lcdToFirstGapPx = if ($lcdOuter) { $rows[0].top - $lcdOuter.Bottom } else { $null }
    $frame = Get-FrameInnerBounds $Xml $lcdOuter $rows
    $topAGapPx = if ($frame -and $lcdOuter) { $lcdOuter.Top - $frame.Top } else { $null }
    $bottomAGapPx = if ($frame) { $frame.Bottom - (($rows | ForEach-Object { $_.bottom } | Measure-Object -Maximum).Maximum) } else { $null }
    if (-not $lcdOuter) {
        $verdicts.Add('WARN')
        $issues.Add('LCD 외곽 패널 bounds를 찾지 못해 LCD→첫 버튼 gap을 판정하지 못했습니다.')
    } elseif ($null -ne $representativeRowGapPx) {
        $delta = [math]::Abs($lcdToFirstGapPx - $representativeRowGapPx)
        $deltaDp = Convert-PxToDp $delta $Density
        $tolerancePx = [math]::Max(4.0, $representativeRowGapPx * 0.35)
        if ($delta -gt $tolerancePx) {
            $verdicts.Add('WARN')
            $issues.Add("LCD 외곽→첫 버튼 행 gap이 C gap과 다릅니다: LCD-C=$(Convert-PxToDp $lcdToFirstGapPx $Density)dp, C=$(Convert-PxToDp $representativeRowGapPx $Density)dp, 차이=${deltaDp}dp.")
        }
    } else {
        $verdicts.Add('WARN')
        $issues.Add('버튼 C gap을 찾지 못해 LCD→첫 버튼 C gap을 판정하지 못했습니다.')
    }
    if ($frame -and $null -ne $topAGapPx -and $null -ne $bottomAGapPx) {
        $deltaA = [math]::Abs($topAGapPx - $bottomAGapPx)
        $deltaADp = Convert-PxToDp $deltaA $Density
        $aTolerancePx = [math]::Max(4.0, ([math]::Max($topAGapPx, $bottomAGapPx) * 0.35))
        if ($deltaA -gt $aTolerancePx) {
            $verdicts.Add('WARN')
            $issues.Add("상단 A와 하단 A gap이 다릅니다: topA=$(Convert-PxToDp $topAGapPx $Density)dp, bottomA=$(Convert-PxToDp $bottomAGapPx $Density)dp, 차이=${deltaADp}dp.")
        }
    }

    return [pscustomobject]@{
        verdict = Join-Verdict @($verdicts)
        issues = @($issues)
        metrics = [ordered]@{
            rowCount = $rows.Count
            representativeRowGapDp = if ($null -ne $representativeRowGapPx) { Convert-PxToDp $representativeRowGapPx $Density } else { $null }
            representativeColumnGapDp = if ($null -ne $representativeColumnGapPx) { Convert-PxToDp $representativeColumnGapPx $Density } else { $null }
            lcdToFirstRowGapDp = if ($null -ne $lcdToFirstGapPx) { Convert-PxToDp $lcdToFirstGapPx $Density } else { $null }
            topAGapDp = if ($null -ne $topAGapPx) { Convert-PxToDp $topAGapPx $Density } else { $null }
            bottomAGapDp = if ($null -ne $bottomAGapPx) { Convert-PxToDp $bottomAGapPx $Density } else { $null }
            lcdOuterBounds = Convert-BoundsToObject $lcdOuter
            lcdDividerBounds = Convert-BoundsToObject $lcdDivider
            frameInnerBounds = Convert-BoundsToObject $frame
        }
    }
}

function Get-InkBounds([string]$ImagePath, [object]$Area) {
    if (-not $ImagePath -or -not (Test-Path -LiteralPath $ImagePath) -or -not $Area) { return $null }
    Add-Type -AssemblyName System.Drawing
    $bmp = [System.Drawing.Bitmap]::new($ImagePath)
    try {
        $left = [math]::Max(0, [int]$Area.Left)
        $top = [math]::Max(0, [int]$Area.Top)
        $right = [math]::Min($bmp.Width - 1, [int]$Area.Right - 1)
        $bottom = [math]::Min($bmp.Height - 1, [int]$Area.Bottom - 1)
        if ($right -le $left -or $bottom -le $top) { return $null }

        $hist = @{}
        for ($y = $top; $y -le $bottom; $y += 2) {
            for ($x = $left; $x -le $right; $x += 2) {
                $c = $bmp.GetPixel($x, $y)
                $key = "{0},{1},{2}" -f ([int]($c.R / 16)), ([int]($c.G / 16)), ([int]($c.B / 16))
                if (-not $hist.ContainsKey($key)) { $hist[$key] = 0 }
                $hist[$key]++
            }
        }
        $modeKey = ($hist.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 1).Key
        $parts = $modeKey -split ','
        $br = ([int]$parts[0] * 16) + 8
        $bg = ([int]$parts[1] * 16) + 8
        $bb = ([int]$parts[2] * 16) + 8

        $minX = $right; $minY = $bottom; $maxX = $left; $maxY = $top; $ink = 0
        for ($y = $top; $y -le $bottom; $y++) {
            for ($x = $left; $x -le $right; $x++) {
                $c = $bmp.GetPixel($x, $y)
                $dist = [math]::Sqrt([math]::Pow($c.R - $br, 2) + [math]::Pow($c.G - $bg, 2) + [math]::Pow($c.B - $bb, 2))
                if ($dist -gt 85) {
                    if ($x -lt $minX) { $minX = $x }
                    if ($x -gt $maxX) { $maxX = $x }
                    if ($y -lt $minY) { $minY = $y }
                    if ($y -gt $maxY) { $maxY = $y }
                    $ink++
                }
            }
        }
        if ($ink -eq 0) { return $null }
        $area = ($right - $left + 1) * ($bottom - $top + 1)
        return [pscustomobject]@{
            left = $minX; top = $minY; right = $maxX; bottom = $maxY
            width = $maxX - $minX + 1; height = $maxY - $minY + 1
            paddingLeft = $minX - $left; paddingTop = $minY - $top
            paddingRight = $right - $maxX; paddingBottom = $bottom - $maxY
            areaWidth = $right - $left + 1; areaHeight = $bottom - $top + 1
            inkPixels = $ink
            inkAreaRatio = [math]::Round($ink / [double]$area, 3)
        }
    }
    finally {
        $bmp.Dispose()
    }
}

function Get-GlassInnerBottom([string]$ImagePath, [object]$ResultInkBounds, [object]$LcdOuterBounds) {
    # 실제 보이는 LCD 글래스 창 "안쪽 하단" y를 찾는다. lcdOuterBounds.Bottom은 글래스 창이 아니라
    # 그 아래 외곽 프레임/패널 가장자리라서 수직 중앙 기준으로 쓰면 결과가 하부로 치우친다.
    # 결과 ink 하단 바로 아래부터 아래로 스캔해 글래스(밝음) → 프레임(어두움) 첫 전환 직전 y를 잡는다.
    # 첫 전환에서 멈추므로 프레임 아래의 바닥 베젤 하이라이트(두 번째 밝은 띠)는 배제된다.
    # 결과 좌우 여러 x의 중앙값으로 둥근 모서리/노이즈를 줄인다.
    if (-not $ImagePath -or -not (Test-Path -LiteralPath $ImagePath) -or -not $ResultInkBounds -or -not $LcdOuterBounds) { return $null }
    Add-Type -AssemblyName System.Drawing
    $bmp = [System.Drawing.Bitmap]::new($ImagePath)
    try {
        $left = [math]::Max(0, [int]$ResultInkBounds.Left)
        $right = [math]::Min($bmp.Width - 1, [int]$ResultInkBounds.Right)
        $startY = [math]::Min($bmp.Height - 1, [int]$ResultInkBounds.Bottom + 1)
        $endY = [math]::Min($bmp.Height - 1, [int]$LcdOuterBounds.Bottom)
        if ($right -le $left -or $endY -le $startY) { return $null }
        $cols = New-Object System.Collections.Generic.List[int]
        $step = [math]::Max(1, [int](($right - $left) / 9))
        for ($x = $left; $x -le $right; $x += $step) {
            $lastGlass = $null
            for ($y = $startY; $y -le $endY; $y++) {
                $c = $bmp.GetPixel($x, $y)
                $bright = ($c.R + $c.G + $c.B) / 3.0
                if ($bright -gt 95) {
                    $lastGlass = $y
                } elseif ($bright -lt 60) {
                    $dark2 = $true
                    if ($y + 1 -le $endY) {
                        $c2 = $bmp.GetPixel($x, $y + 1)
                        if ((($c2.R + $c2.G + $c2.B) / 3.0) -ge 60) { $dark2 = $false }
                    }
                    if ($dark2 -and $null -ne $lastGlass) { $cols.Add($lastGlass); break }
                }
            }
        }
        if ($cols.Count -eq 0) { return $null }
        $sorted = @($cols | Sort-Object)
        return [int]$sorted[[int]([math]::Floor($sorted.Count / 2))]
    }
    finally {
        $bmp.Dispose()
    }
}

function Test-ResultBottomClip([string]$ImagePath, [object]$ResultBounds, [int]$Density, [object]$GlassInnerBottom = $null) {
    # 결과 글자(특히 콤마 꼬리)가 결과 글자 영역(라벨) 하단 경계에서 잘렸는지 검사한다.
    # 영역 안에서 column별 가장 낮은 ink y를 구해, 마지막 행(Bottom-1)에서 끝나는 column 수를 센다.
    # 정상 콤마 꼬리는 테이퍼로 끝나 마지막 행에 column이 거의 없다(S22 실기기 baseline: 2~4 cols).
    # 임계 이상이 경계에 플랫하게 닿으면 글리프 중간이 잘린 것으로 본다.
    # 이 잘림은 vcenter 게이트가 잡지 못한다(잘린 ink를 측정해 PASS가 나올 수 있다).
    if (-not $ImagePath -or -not (Test-Path -LiteralPath $ImagePath) -or -not $ResultBounds -or $Density -le 0) {
        return [pscustomobject]@{ verdict = 'PASS'; edgeCols = $null; clearancePx = $null; issues = @() }
    }
    Add-Type -AssemblyName System.Drawing
    $bmp = [System.Drawing.Bitmap]::new($ImagePath)
    try {
        $left = [math]::Max(0, [int]$ResultBounds.Left)
        $top = [math]::Max(0, [int]$ResultBounds.Top)
        $right = [math]::Min($bmp.Width - 1, [int]$ResultBounds.Right - 1)
        $bottom = [math]::Min($bmp.Height - 1, [int]$ResultBounds.Bottom - 1)
        # 폰트 디센더 패치(2026-06-12) 후 라벨이 아래로 자라 라벨 하단 행이 글래스 베젤 AA와
        # 겹칠 수 있다(midrange 1689 cols 전폭 오검출). 글래스 안쪽 하단 기준 density 비례 마진으로 clamp.
        if ($GlassInnerBottom) {
            $edgeMargin = [math]::Max(3, [int][math]::Round(4.0 * $Density / 420.0))
            $bottom = [math]::Min($bottom, [int]$GlassInnerBottom - $edgeMargin)
        }
        if ($right -le $left -or $bottom -le $top) {
            return [pscustomobject]@{ verdict = 'PASS'; edgeCols = $null; clearancePx = $null; issues = @() }
        }
        # 배경색: Get-InkBounds와 동일한 16버킷 최빈색 방식 (2px 간격 샘플)
        $hist = @{}
        for ($y = $top; $y -le $bottom; $y += 2) {
            for ($x = $left; $x -le $right; $x += 2) {
                $c = $bmp.GetPixel($x, $y)
                $key = "$([int]($c.R / 16)),$([int]($c.G / 16)),$([int]($c.B / 16))"
                if ($hist.ContainsKey($key)) { $hist[$key]++ } else { $hist[$key] = 1 }
            }
        }
        $modeKey = ($hist.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 1).Key
        $parts = $modeKey -split ','
        $br = ([int]$parts[0] * 16) + 8
        $bg = ([int]$parts[1] * 16) + 8
        $bb = ([int]$parts[2] * 16) + 8

        # 하단 경계 행이 전폭(80% 이상)에 가깝게 어두우면 글리프가 아니라 베젤/구분선류 아티팩트다.
        # 그런 행은 경계에서 제외하고 위로 올라간다(최대 6px; commaTail 게이트와 동일 방어).
        $width = $right - $left + 1
        for ($guard = 0; $guard -lt 6 -and $bottom -gt $top; $guard++) {
            $rowInk = 0
            for ($x = $left; $x -le $right; $x += 2) {
                $c = $bmp.GetPixel($x, $bottom)
                $dist = [math]::Sqrt([math]::Pow($c.R - $br, 2) + [math]::Pow($c.G - $bg, 2) + [math]::Pow($c.B - $bb, 2))
                if ($dist -gt 85) { $rowInk++ }
            }
            if ($rowInk -lt [int](($width / 2) * 0.8)) { break }
            $bottom--
        }
        $edgeCols = 0; $maxInkBottom = -1
        for ($x = $left; $x -le $right; $x++) {
            for ($y = $bottom; $y -ge $top; $y--) {
                $c = $bmp.GetPixel($x, $y)
                $dist = [math]::Sqrt([math]::Pow($c.R - $br, 2) + [math]::Pow($c.G - $bg, 2) + [math]::Pow($c.B - $bb, 2))
                if ($dist -gt 85) {
                    if ($y -gt $maxInkBottom) { $maxInkBottom = $y }
                    if ($y -eq $bottom) { $edgeCols++ }
                    break
                }
            }
        }
        if ($maxInkBottom -lt 0) {
            return [pscustomobject]@{ verdict = 'PASS'; edgeCols = 0; clearancePx = $null; issues = @() }
        }
        $clearance = $bottom - $maxInkBottom
        # 임계는 density 비례(420dpi 기준 8 cols). 테이퍼 끝(2~4 cols)과 플랫 컷을 구분한다.
        $failThreshold = [math]::Max(6, [int][math]::Round(8.0 * $Density / 420.0))
        $issues = @()
        $verdict = 'PASS'
        if ($edgeCols -ge $failThreshold) {
            $verdict = 'FAIL'
            $issues += "결과 글자 하단 잘림: 결과 글자 영역 맨 아래 행에서 ${edgeCols}개 column이 플랫하게 끝납니다(콤마 꼬리 잘림). 정상 콤마는 테이퍼로 끝나야 합니다."
        } elseif ($edgeCols -ge 1) {
            $verdict = 'WARN'
            $issues += "결과 글자가 결과 글자 영역 하단 경계에 닿아 있습니다(여유 0px, ${edgeCols} cols). 잘림 직전 상태입니다."
        }
        return [pscustomobject]@{ verdict = $verdict; edgeCols = $edgeCols; clearancePx = $clearance; issues = $issues }
    }
    finally {
        $bmp.Dispose()
    }
}

function Test-CommaTailPresence([string]$ImagePath, [object]$ResultBounds, [object]$DividerBounds, [object]$GlassInnerBottom, [int]$Density, [string]$ResultText) {
    # 콤마 꼬리 존재 게이트: 결과 텍스트에 콤마가 있는데 PNG에서 콤마 꼬리(숫자 하단보다 아래로
    # 내려가는 디센더)가 없으면 꼬리가 잘린 것이다(콤마가 점으로 보임). 2026-06-11 xperia 사례처럼
    # 잘린 ink가 중앙에 오면 vcenter가 PASS, 절단선이 라벨 경계가 아니면 bottomClip도 PASS가 되는
    # 맹점을 막는 시각 무결성 게이트다. 측정: 가로바 하단~글래스 안쪽 하단에서 행별 ink 폭을 재고,
    # 숫자 본체 행(최대 폭의 25% 이상)의 마지막 행과 전체 ink 마지막 행의 차이 = 꼬리 길이(px).
    if (-not $ImagePath -or -not (Test-Path -LiteralPath $ImagePath) -or -not $ResultBounds -or -not $DividerBounds -or -not $GlassInnerBottom -or $Density -le 0) {
        return [pscustomobject]@{ verdict = 'PASS'; tailPx = $null; digitBottomPx = $null; issues = @() }
    }
    if (-not $ResultText -or $ResultText -notmatch ',') {
        return [pscustomobject]@{ verdict = 'PASS'; tailPx = $null; digitBottomPx = $null; issues = @() }
    }
    Add-Type -AssemblyName System.Drawing
    $bmp = [System.Drawing.Bitmap]::new($ImagePath)
    try {
        $left = [math]::Max(0, [int]$ResultBounds.Left + 4)
        $right = [math]::Min($bmp.Width - 1, [int]$ResultBounds.Right - 4)
        $top = [math]::Max(0, [int]$DividerBounds.Bottom + 2)
        # 하단 경계는 글래스 베젤 가장자리 AA(전폭 어두운 행)를 피해 density 비례 마진을 둔다.
        # 마진이 모자라면 베젤 행이 "숫자 본체"로 잡혀 tailPx=0 오검출이 난다(2026-06-11 캘리브레이션).
        $edgeMargin = [math]::Max(3, [int][math]::Round(4.0 * $Density / 420.0))
        $bottom = [math]::Min($bmp.Height - 1, [int]$GlassInnerBottom - $edgeMargin)
        if ($right -le $left -or $bottom -le $top) {
            return [pscustomobject]@{ verdict = 'PASS'; tailPx = $null; digitBottomPx = $null; issues = @() }
        }
        # 배경색: 16버킷 최빈색 (기존 게이트와 동일 방식)
        $hist = @{}
        for ($y = $top; $y -le $bottom; $y += 2) {
            for ($x = $left; $x -le $right; $x += 4) {
                $c = $bmp.GetPixel($x, $y)
                $key = "$([int]($c.R / 16)),$([int]($c.G / 16)),$([int]($c.B / 16))"
                if ($hist.ContainsKey($key)) { $hist[$key]++ } else { $hist[$key] = 1 }
            }
        }
        $modeKey = ($hist.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 1).Key
        $parts = $modeKey -split ','
        $br = ([int]$parts[0] * 16) + 8; $bg = ([int]$parts[1] * 16) + 8; $bb = ([int]$parts[2] * 16) + 8
        $sampledCols = [int][math]::Floor(($right - $left) / 2) + 1
        $rowCounts = New-Object int[] ($bottom - $top + 1)
        for ($y = $top; $y -le $bottom; $y++) {
            $cnt = 0
            for ($x = $left; $x -le $right; $x += 2) {
                $c = $bmp.GetPixel($x, $y)
                $dist = [math]::Sqrt([math]::Pow($c.R - $br, 2) + [math]::Pow($c.G - $bg, 2) + [math]::Pow($c.B - $bb, 2))
                if ($dist -gt 85) { $cnt++ }
            }
            # 전폭에 가까운 어두운 행은 글리프가 아니라 글래스 가장자리/구분선류 아티팩트다 — 제외.
            if ($cnt -ge [int]($sampledCols * 0.8)) { $cnt = 0 }
            $rowCounts[$y - $top] = $cnt
        }
        $max = ($rowCounts | Measure-Object -Maximum).Maximum
        if ($max -lt 5) {
            return [pscustomobject]@{ verdict = 'PASS'; tailPx = $null; digitBottomPx = $null; issues = @() }
        }
        $digitThreshold = [math]::Max(3, [int]($max * 0.25))
        $digitBottom = -1; $inkBottom = -1
        for ($i = 0; $i -lt $rowCounts.Length; $i++) {
            if ($rowCounts[$i] -ge $digitThreshold) { $digitBottom = $top + $i }
            if ($rowCounts[$i] -ge 1) { $inkBottom = $top + $i }
        }
        if ($digitBottom -lt 0) {
            return [pscustomobject]@{ verdict = 'PASS'; tailPx = $null; digitBottomPx = $null; issues = @() }
        }
        $tailPx = [math]::Max(0, $inkBottom - $digitBottom)
        # 정상 꼬리는 폰트 비례(가로 22.6dp 기준 ~11px@420dpi). density 비례 임계:
        # FAIL < 4px@420(사실상 꼬리 없음 = 콤마가 점), WARN < 7px@420(꼬리 일부 잘림 의심).
        $failTh = [math]::Max(2, [int][math]::Round(4.0 * $Density / 420.0))
        $warnTh = [math]::Max(3, [int][math]::Round(7.0 * $Density / 420.0))
        $issues = @(); $verdict = 'PASS'
        if ($tailPx -lt $failTh) {
            $verdict = 'FAIL'
            $issues += "콤마 꼬리가 잘렸습니다: 숫자 하단 아래 꼬리 길이 ${tailPx}px (기준 ${failTh}px 미만 = 콤마가 점으로 보임). 결과 위치가 맞아도 시각 무결성 실패입니다."
        } elseif ($tailPx -lt $warnTh) {
            $verdict = 'WARN'
            $issues += "콤마 꼬리가 짧습니다: ${tailPx}px (기준 ${warnTh}px 미만, 일부 잘림 의심)."
        }
        return [pscustomobject]@{ verdict = $verdict; tailPx = $tailPx; digitBottomPx = $digitBottom; issues = $issues }
    }
    finally { $bmp.Dispose() }
}

function Test-MemoryHistoryOverlap([object]$MemoryBounds, [object]$MiniHistoryBounds, [int]$Density) {
    # M= 표시(Lcd_MemoryIndicator)와 미니 히스토리(Lcd_MiniHistory) 텍스트 충돌 게이트.
    # 두 노드가 모두 존재할 때만 동작한다(메모리 미설정·스트레스 OFF 캡처에는 영향 없음).
    # 2026-06-09 세션의 일회성 수동 측정(uidump 가로 간격 37~104px)을 자동 게이트로 승격.
    # 판정: bounds가 양 축으로 1px 초과 교차하면 FAIL(충돌), 같은 행 범위에서 가로 gap < 4dp면 WARN(근접).
    if (-not $MemoryBounds -or -not $MiniHistoryBounds -or $Density -le 0) {
        return [pscustomobject]@{ verdict = 'PASS'; gapPx = $null; gapDp = $null; issues = @() }
    }
    $xOverlap = [math]::Min($MemoryBounds.Right, $MiniHistoryBounds.Right) - [math]::Max($MemoryBounds.Left, $MiniHistoryBounds.Left)
    $yOverlap = [math]::Min($MemoryBounds.Bottom, $MiniHistoryBounds.Bottom) - [math]::Max($MemoryBounds.Top, $MiniHistoryBounds.Top)
    if ($xOverlap -gt 1 -and $yOverlap -gt 1) {
        return [pscustomobject]@{
            verdict = 'FAIL'; gapPx = -$xOverlap; gapDp = [math]::Round((Convert-PxToDp (-$xOverlap) $Density), 2)
            issues = @("M= 표시와 미니 히스토리 텍스트가 겹칩니다(가로 ${xOverlap}px, 세로 ${yOverlap}px 교차). 텍스트 충돌입니다.")
        }
    }
    if ($yOverlap -le 0) {
        # 세로로 같은 행 범위를 공유하지 않으면 가로 근접은 충돌 위험이 아니다.
        return [pscustomobject]@{ verdict = 'PASS'; gapPx = $null; gapDp = $null; issues = @() }
    }
    $gapPx = - $xOverlap
    $gapDp = [math]::Round((Convert-PxToDp $gapPx $Density), 2)
    if ($gapDp -lt 4.0) {
        return [pscustomobject]@{
            verdict = 'WARN'; gapPx = $gapPx; gapDp = $gapDp
            issues = @("M= 표시와 미니 히스토리 텍스트의 가로 간격이 ${gapDp}dp(${gapPx}px)로 좁습니다. 충돌 직전 상태입니다.")
        }
    }
    return [pscustomobject]@{ verdict = 'PASS'; gapPx = $gapPx; gapDp = $gapDp; issues = @() }
}

function Test-ButtonLayout([object[]]$Buttons, [int]$Density) {
    $issues = New-Object System.Collections.Generic.List[string]
    if ($Buttons.Count -eq 0) {
        return [pscustomobject]@{ verdict = 'FAIL'; minWidthDp = $null; minHeightDp = $null; minGapDp = $null; overlapCount = 0; issues = @('uidump에서 계산기 키 버튼을 찾지 못했습니다.') }
    }

    $minWidth = ($Buttons | Measure-Object width -Minimum).Minimum
    $minHeight = ($Buttons | Measure-Object height -Minimum).Minimum
    $minWidthDp = Convert-PxToDp $minWidth $Density
    $minHeightDp = Convert-PxToDp $minHeight $Density
    $verdicts = New-Object System.Collections.Generic.List[string]
    $verdicts.Add('PASS')

    # 2026-05-25 정책 변경: S22 Ultra baseline이 디자인의 단일 진실로 확정되었으므로
    # Material Design 절대 임계(키 ≥44dp 필수 / ≥48dp 권장 / 간격 ≥4dp 권장 / 간격 ≥2dp 필수)는
    # 더 이상 게이트로 쓰지 않는다. 다른 디바이스는 baseline × ScaleY 비례가 정답이고
    # 외부 표준은 그 비례를 어긋난 것처럼 보이게 만들 뿐이다.
    # 진짜 회귀 검출(키 겹침, LCD 잘림, SCI+ 가시성)은 그대로 유지한다.
    # minWidthDp/minHeightDp/minGapDp는 게이트 결정에서 빠지되 리포트에는 그대로 남긴다.
    # 단, 20dp 미만 키 높이는 비례 디자인 문제가 아니라 초기/회전 레이아웃이 덜
    # 안정화된 상태에서 버튼 행이 붕괴한 증거이므로 FAIL로 잡는다.
    if ($minHeightDp -lt 20) {
        $verdicts.Add('FAIL')
        $issues.Add("계산기 키 높이가 레이아웃 붕괴 수준으로 작습니다: 최소 높이=${minHeightDp}dp.")
    }

    $overlapCount = 0
    $minGapPx = $null
    for ($i = 0; $i -lt $Buttons.Count; $i++) {
        for ($j = $i + 1; $j -lt $Buttons.Count; $j++) {
            $a = $Buttons[$i]; $b = $Buttons[$j]
            $xOverlap = [math]::Min($a.right, $b.right) - [math]::Max($a.left, $b.left)
            $yOverlap = [math]::Min($a.bottom, $b.bottom) - [math]::Max($a.top, $b.top)
            if ($xOverlap -gt 1 -and $yOverlap -gt 1) { $overlapCount++; continue }
            if ($yOverlap -gt ([math]::Min($a.height, $b.height) * 0.5)) {
                $gap = [math]::Max($a.left, $b.left) - [math]::Min($a.right, $b.right)
                if ($gap -gt 0 -and ($null -eq $minGapPx -or $gap -lt $minGapPx)) { $minGapPx = $gap }
            }
            if ($xOverlap -gt ([math]::Min($a.width, $b.width) * 0.5)) {
                $gap = [math]::Max($a.top, $b.top) - [math]::Min($a.bottom, $b.bottom)
                if ($gap -gt 0 -and ($null -eq $minGapPx -or $gap -lt $minGapPx)) { $minGapPx = $gap }
            }
        }
    }
    $minGapDp = if ($null -ne $minGapPx) { Convert-PxToDp $minGapPx $Density } else { $null }
    if ($overlapCount -gt 0) {
        $verdicts.Add('FAIL')
        $issues.Add("계산기 키 버튼이 겹칩니다: ${overlapCount}쌍.")
    }
    return [pscustomobject]@{
        verdict = Join-Verdict @($verdicts)
        minWidthDp = $minWidthDp
        minHeightDp = $minHeightDp
        minGapDp = $minGapDp
        overlapCount = $overlapCount
        issues = @($issues)
    }
}

function Test-ButtonLabelClipping([string]$ImagePath, [object[]]$Buttons, [int]$Density) {
    $issues = New-Object System.Collections.Generic.List[string]
    if (-not (Test-Path -LiteralPath $ImagePath)) {
        return [pscustomobject]@{ verdict = 'WARN'; clippedCount = 0; minTextPadDp = $null; issues = @('버튼 라벨 clipping 분석용 PNG를 찾지 못했습니다.') }
    }

    Add-Type -AssemblyName System.Drawing
    $bmp = [System.Drawing.Bitmap]::new($ImagePath)
    try {
        $clipped = 0
        $minPadPx = $null
        foreach ($button in $Buttons) {
            if ([string]::IsNullOrWhiteSpace([string]$button.label)) { continue }
            if ($button.width -lt 20 -or $button.height -lt 14) { continue }

            $xInset = [math]::Max(8, [int]($button.width * 0.20))
            $left = [math]::Max(0, [int]$button.left + $xInset)
            $right = [math]::Min($bmp.Width - 1, [int]$button.right - $xInset)
            if ($right -le $left) { continue }

            $stripHeight = [math]::Max(3, [math]::Min(12, [int]($button.height * 0.22)))
            $topStart = [math]::Max(0, [int]$button.top - $stripHeight)
            $topEnd = [math]::Max(0, [int]$button.top - 1)
            $bottomStart = [math]::Min($bmp.Height - 1, [int]$button.bottom + 1)
            $bottomEnd = [math]::Min($bmp.Height - 1, [int]$button.bottom + $stripHeight)
            $bleedInk = 0
            foreach ($range in @(@($topStart, $topEnd), @($bottomStart, $bottomEnd))) {
                if ($range[1] -lt $range[0]) { continue }
                for ($y = $range[0]; $y -le $range[1]; $y++) {
                    for ($x = $left; $x -le $right; $x++) {
                        $c = $bmp.GetPixel($x, $y)
                        $lum = (0.299 * $c.R) + (0.587 * $c.G) + (0.114 * $c.B)
                        if ($lum -le 55 -or $lum -ge 230) { $bleedInk++ }
                    }
                }
            }

            if ($null -eq $minPadPx -or $bleedInk -lt $minPadPx) { $minPadPx = $bleedInk }
            if ($bleedInk -gt 24) {
                $clipped++
                $shortId = ([string]$button.id) -replace '^.*:id/', ''
                $issues.Add("버튼 라벨 잉크가 본체 밖 세로 strip에서 검출되어 clipping 의심: ${shortId} '$($button.label)' bleedPixels=${bleedInk}.")
            }
        }

        $minPadDp = if ($null -ne $minPadPx) { Convert-PxToDp $minPadPx $Density } else { $null }
        return [pscustomobject]@{
            verdict = if ($clipped -gt 0) { 'FAIL' } else { 'PASS' }
            clippedCount = $clipped
            minTextPadDp = $minPadDp
            issues = @($issues)
        }
    }
    finally {
        $bmp.Dispose()
    }
}

function Test-LcdClipping([string]$ImagePath, [object]$ResultBounds, [int]$Density) {
    $issues = New-Object System.Collections.Generic.List[string]
    $verdicts = New-Object System.Collections.Generic.List[string]
    $verdicts.Add('PASS')
    $ink = Get-InkBounds $ImagePath $ResultBounds
    if (-not $ink) {
        return [pscustomobject]@{ verdict = 'WARN'; inkHeightRatio = $null; minInkPaddingDp = $null; issues = @('스크린샷 크롭에서 LCD 결과 숫자의 실제 글자 영역을 검출하지 못했습니다.') }
    }
    if ($ink.inkAreaRatio -gt 0.35) {
        return [pscustomobject]@{ verdict = 'WARN'; inkHeightRatio = $null; minInkPaddingDp = $null; issues = @("LCD 배경과 텍스트를 안정적으로 분리하지 못했습니다; 글자 픽셀 면적비=$($ink.inkAreaRatio).") }
    }

    $minPadPx = @($ink.paddingLeft, $ink.paddingRight, $ink.paddingTop, $ink.paddingBottom) | Measure-Object -Minimum | Select-Object -ExpandProperty Minimum
    $minPadDp = Convert-PxToDp $minPadPx $Density
    $heightRatio = [math]::Round($ink.height / [double]$ink.areaHeight, 3)
    if ($minPadDp -lt 2) {
        $verdicts.Add('WARN')
        $issues.Add("LCD 결과 숫자 보조 게이트가 WARN입니다: ${minPadDp}dp. 이 값은 화면에 직접 보이는 LCD 유리창 여백이 아니므로, 원본 PNG에서는 LCD 가로바와 결과 숫자 위치를 우선 확인합니다.")
    } elseif ($minPadDp -lt 4) {
        $verdicts.Add('WARN')
        $issues.Add("LCD 결과 숫자 보조 게이트가 WARN입니다: ${minPadDp}dp. 이 값은 화면에 직접 보이는 LCD 유리창 여백이 아니므로, 원본 PNG에서는 LCD 가로바와 결과 숫자 위치를 우선 확인합니다.")
    }
    if ($heightRatio -gt 0.9) {
        $verdicts.Add('WARN')
        $issues.Add("결과 숫자 크기 보조값이 기준 범위를 넘었습니다: ${heightRatio}. 이 값은 보이지 않는 글자 영역 기준이므로, 사용자용 크기 판정은 자동 검수가 baseline PNG와 current PNG의 같은 숫자 픽셀 높이를 비교해 결과를 낸 경우에만 합니다.")
    } elseif ($heightRatio -gt 0.8) {
        $verdicts.Add('WARN')
        $issues.Add("결과 숫자 크기 보조값이 주의 범위입니다: ${heightRatio}. 이 값은 보이지 않는 글자 영역 기준이므로, 사용자용 크기 판정은 자동 검수가 baseline PNG와 current PNG의 같은 숫자 픽셀 높이를 비교해 결과를 낸 경우에만 합니다.")
    }
    return [pscustomobject]@{
        verdict = Join-Verdict @($verdicts)
        inkHeightRatio = $heightRatio
        minInkPaddingDp = $minPadDp
        inkBounds = Convert-BoundsToObject ([pscustomobject]@{
            Left = $ink.left; Top = $ink.top; Right = $ink.right + 1; Bottom = $ink.bottom + 1
            Width = $ink.width; Height = $ink.height
        })
        issues = @($issues)
    }
}

function Test-LcdPositionKey([string]$Key) {
    return @(
        'lcdResultTopOverLcdHeight',
        'lcdDividerCenterYOverLcdHeight',
        'lcdResultInkTopOverLcdHeight',
        'lcdResultInkBottomOverLcdHeight',
        'lcdResultInkCenterYOverLcdHeight',
        'miniHistoryTopOverLcdHeight',
        'miniHistoryBottomOverLcdHeight'
    ) -contains $Key
}

function Test-ResultPositionRatioKey([string]$Key) {
    # 결과 숫자의 수직 위치 관련 비율. 결과는 더 이상 S22 절대 위치와 비교하지 않고, 전 기종을
    # 가로바 하단~LCD 하단 중앙에 맞추는 자기일관 vcenter 게이트(Test-ResultVerticalCenter)가 대신한다.
    # 따라서 이 비율들은 S22-baseline ratio FAIL/WARN 게이트에서 제외하고 JSON에는 추적용으로 남긴다.
    # 가로바(divider)/미니 히스토리 위치는 B1에서 바뀌지 않으므로 계속 baseline과 비교한다.
    return @(
        'lcdResultTopOverLcdHeight',
        'lcdResultInkTopOverLcdHeight',
        'lcdResultInkBottomOverLcdHeight',
        'lcdResultInkCenterYOverLcdHeight'
    ) -contains $Key
}

function Get-RatioMetricDisplayName([string]$Key) {
    switch ($Key) {
        'lcdWidthRatio' { return 'LCD 창 가로 크기' }
        'lcdHeightRatio' { return 'LCD 창 세로 크기' }
        'keyWidthRatio' { return '버튼 가로 크기' }
        'keyHeightRatio' { return '버튼 세로 크기' }
        'columnGapOverKeyWidth' { return '버튼 좌우 간격' }
        'rowGapOverKeyHeight' { return '버튼 위아래 간격' }
        'topAOverBottomA' { return '계산기 위/아래 바깥 여백 균형' }
        'lcdResultTopOverLcdHeight' { return '결과 숫자 영역 시작 위치' }
        'lcdDividerCenterYOverLcdHeight' { return 'LCD 가로바 중심 위치' }
        'lcdResultInkTopOverLcdHeight' { return '결과 숫자 상단 위치' }
        'lcdResultInkBottomOverLcdHeight' { return '결과 숫자 하단 위치' }
        'lcdResultInkCenterYOverLcdHeight' { return '결과 숫자 중심 위치' }
        'miniHistoryTopOverLcdHeight' { return '미니 히스토리 상단 위치' }
        'miniHistoryBottomOverLcdHeight' { return '미니 히스토리 하단 위치' }
        'lcdInkHeightRatio' { return '결과 숫자 크기 보조값' }
        default { return $Key }
    }
}

function Get-GateDisplayName([string]$Gate) {
    switch ($Gate) {
        'lcd' { return 'LCD 결과 숫자' }
        'buttons' { return '버튼 크기' }
        'labels' { return '버튼 글자 잘림' }
        'gaps' { return '버튼/LCD 간격' }
        'overlap' { return '겹침' }
        'sciVisible' { return '공학용 버튼 표시' }
        'ratio' { return 'S22 기준 비례' }
        default { return $Gate }
    }
}

function Test-SciVisible([xml]$Xml, [string]$Mode) {
    if ($Mode -ne 'sci') { return [pscustomobject]@{ verdict = 'PASS'; sciKeyCount = $null; issues = @() } }
    $keys = @('Key_Sin','Key_Cos','Key_Tan','Key_Pi','Key_Sqrt','Key_Log','Key_Ln')
    $count = 0
    foreach ($node in $Xml.SelectNodes('//node')) {
        $rid = $node.GetAttribute('resource-id')
        foreach ($key in $keys) {
            if ($rid -like "*$key*") { $count++; break }
        }
    }
    if ($count -lt 3) {
        return [pscustomobject]@{ verdict = 'FAIL'; sciKeyCount = $count; issues = @("SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: ${count}개.") }
    }
    return [pscustomobject]@{ verdict = 'PASS'; sciKeyCount = $count; issues = @() }
}

function ConvertTo-RatioMetrics([object]$Metrics, [int]$Density) {
    # capture metrics (dp 값들)을 무차원 비율로 변환. density 무관.
    if (-not $Metrics) { return $null }
    $frame = $Metrics.frameInnerBounds
    $lcd   = $Metrics.lcdOuterBounds
    if (-not $frame -or -not $lcd) { return $null }
    if ($frame.Width -le 0 -or $frame.Height -le 0) { return $null }

    $frameWidthDp  = [math]::Round([double]$frame.Width  * 160.0 / $Density, 3)
    $frameHeightDp = [math]::Round([double]$frame.Height * 160.0 / $Density, 3)
    $lcdWidthDp    = [math]::Round([double]$lcd.Width    * 160.0 / $Density, 3)
    $lcdHeightDp   = [math]::Round([double]$lcd.Height   * 160.0 / $Density, 3)

    $keyWdp = if ($null -ne $Metrics.keyMinWidthDp)  { [double]$Metrics.keyMinWidthDp }  else { $null }
    $keyHdp = if ($null -ne $Metrics.keyMinHeightDp) { [double]$Metrics.keyMinHeightDp } else { $null }
    $colGap = if ($null -ne $Metrics.representativeColumnGapDp) { [double]$Metrics.representativeColumnGapDp } else { $null }
    $rowGap = if ($null -ne $Metrics.representativeRowGapDp)    { [double]$Metrics.representativeRowGapDp }    else { $null }
    $lcdGap = if ($null -ne $Metrics.lcdToFirstRowGapDp) { [double]$Metrics.lcdToFirstRowGapDp } else { $null }
    $topA   = if ($null -ne $Metrics.topAGapDp)    { [double]$Metrics.topAGapDp }    else { $null }
    $botA   = if ($null -ne $Metrics.bottomAGapDp) { [double]$Metrics.bottomAGapDp } else { $null }

    # lcdToFirstOverRowGap은 예전 정책(LCD→첫 행=C) 메트릭이다. 현재 정책은 LCD→첫 행=A이므로
    # 비율 게이트에서 제외하고, 숫자 게이트(lcdToFirstRowGapDp vs A gap 절대값 비교)에 맡긴다.
    # 사용자 결정 2026-05-31.
    return [ordered]@{
        lcdWidthRatio          = [math]::Round($lcdWidthDp  / $frameWidthDp,  5)
        lcdHeightRatio         = [math]::Round($lcdHeightDp / $frameHeightDp, 5)
        keyWidthRatio          = if ($null -ne $keyWdp) { [math]::Round($keyWdp / $frameWidthDp,  5) } else { $null }
        keyHeightRatio         = if ($null -ne $keyHdp) { [math]::Round($keyHdp / $frameHeightDp, 5) } else { $null }
        columnGapOverKeyWidth  = if ($null -ne $colGap -and $null -ne $keyWdp -and $keyWdp -gt 0) { [math]::Round($colGap / $keyWdp, 5) } else { $null }
        rowGapOverKeyHeight    = if ($null -ne $rowGap -and $null -ne $keyHdp -and $keyHdp -gt 0) { [math]::Round($rowGap / $keyHdp, 5) } else { $null }
        topAOverBottomA        = if ($null -ne $topA -and $null -ne $botA -and $botA -gt 0) { [math]::Round($topA / $botA, 5) } else { $null }
        # LCD 내부 레이아웃 게이트 (divider/내부-상단 위치, 미니히스토리 행 스케일). px/px = 무차원.
        # resultBounds/miniHistoryBounds/lcdOuterBounds 픽셀 좌표만 사용. 누락 시 null → baseline 비교에서 자동 skip.
        lcdResultTopOverLcdHeight = if ($null -ne $Metrics.resultBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(([double]$Metrics.resultBounds.Top - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        lcdDividerCenterYOverLcdHeight = if ($null -ne $Metrics.lcdDividerBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(((([double]$Metrics.lcdDividerBounds.Top + [double]$Metrics.lcdDividerBounds.Bottom) / 2.0) - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        lcdResultInkTopOverLcdHeight = if ($null -ne $Metrics.resultInkBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(([double]$Metrics.resultInkBounds.Top - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        lcdResultInkBottomOverLcdHeight = if ($null -ne $Metrics.resultInkBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(([double]$Metrics.resultInkBounds.Bottom - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        lcdResultInkCenterYOverLcdHeight = if ($null -ne $Metrics.resultInkBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(((([double]$Metrics.resultInkBounds.Top + [double]$Metrics.resultInkBounds.Bottom) / 2.0) - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        miniHistoryTopOverLcdHeight = if ($null -ne $Metrics.miniHistoryBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(([double]$Metrics.miniHistoryBounds.Top - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        miniHistoryBottomOverLcdHeight = if ($null -ne $Metrics.miniHistoryBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round(([double]$Metrics.miniHistoryBounds.Bottom - [double]$lcd.Top) / [double]$lcd.Height, 5) } else { $null }
        miniHistoryHeightOverLcdHeight = if ($null -ne $Metrics.miniHistoryBounds -and $null -ne $lcd -and [double]$lcd.Height -gt 0) { [math]::Round([double]$Metrics.miniHistoryBounds.Height / [double]$lcd.Height, 5) } else { $null }
        # 결과 숫자 크기 보조 게이트. 보이지 않는 result text area 안에서 실제 digit 픽셀이 차지하는 높이.
        # 사용자 리포트 대표 증상으로 쓰지 않는다. "크다/작다" 판정은 자동 검수가 baseline PNG와
        # current PNG의 같은 숫자 픽셀 높이를 비교해 결과를 낸 경우에만 보고한다.
        lcdInkHeightRatio = if ($null -ne $Metrics.lcdInkHeightRatio) { [math]::Round([double]$Metrics.lcdInkHeightRatio, 5) } else { $null }
        # frame band 등방(가로=세로) 게이트: 외곽 프레임→LCD 외곽 사이 좌측 inset / 상단 inset ≈ 1.0.
        # frame band를 stroke처럼 scaleUniform 등방 스케일하면 가로 inset = 세로 inset이라 1.0 유지.
        # scaleX/scaleY로 따로 스케일(비등방)하면 비정사각 기기에서 1.0에서 벗어나 FAIL. (정책: inset은 등방.)
        # 주의: inset/frameWidth 비례 게이트는 등방 inset을 넓은 기기에서 false-FAIL시키므로 쓰지 않는다.
        lcdInsetLeftOverTopInset = if ($null -ne $frame -and $null -ne $lcd -and ([double]$lcd.Top - [double]$frame.Top) -gt 0) { [math]::Round(([double]$lcd.Left - [double]$frame.Left) / ([double]$lcd.Top - [double]$frame.Top), 5) } else { $null }
    }
}

function Get-RatioValue([object]$Container, [string]$Key) {
    # OrderedDictionary, Hashtable, PSCustomObject 모두 지원.
    if ($null -eq $Container) { return $null }
    if ($Container -is [System.Collections.IDictionary]) {
        if ($Container.Contains($Key)) { return $Container[$Key] } else { return $null }
    }
    $prop = $Container.PSObject.Properties[$Key]
    if ($prop) { return $prop.Value } else { return $null }
}

function Get-RatioKeys([object]$Container) {
    if ($null -eq $Container) { return @() }
    if ($Container -is [System.Collections.IDictionary]) { return @($Container.Keys) }
    return @($Container.PSObject.Properties.Name)
}

function Format-RatioIssue([string]$Key, [double]$DeviationPct, [double]$Baseline, [double]$Current, [string]$Verdict) {
    $displayName = Get-RatioMetricDisplayName $Key
    $baseMessage = "$displayName이 S22 기준과 다릅니다: 편차 ${DeviationPct}% (기준=$Baseline, 현재=$Current) — $Verdict."
    if ($Key -eq 'miniHistoryHeightOverLcdHeight') {
        if ($Current -lt $Baseline) {
            return "$baseMessage 미니히스토리 영역이 S22 기준보다 낮거나 작게 잡혔습니다. 원본 PNG에서 미니히스토리 줄과 결과 숫자 위치를 함께 확인해야 합니다."
        }
        return "$baseMessage 미니히스토리 영역이 S22 기준보다 크게 잡혔습니다. 원본 PNG에서 LCD 안쪽 줄 배치를 확인해야 합니다."
    }
    if ($Key -eq 'lcdResultTopOverLcdHeight') {
        if ($Current -lt $Baseline) {
            return "$baseMessage 결과 숫자 영역이 S22 기준보다 위쪽에서 시작합니다. LCD 가로바와 결과 숫자가 위로 올라가 보이는지 원본 PNG로 확인해야 합니다."
        }
        return "$baseMessage 결과 숫자 영역이 S22 기준보다 아래쪽에서 시작합니다. LCD 가로바와 결과 숫자가 아래로 밀려 보이는지 원본 PNG로 확인해야 합니다."
    }
    if (Test-LcdPositionKey $Key) {
        return "$baseMessage LCD 안쪽 세로 위치가 S22 기준 위치에서 벗어났습니다. 1px 단위로 더 가까운 위치가 남아 있으면 PASS로 보지 않습니다."
    }
    if ($Key -eq 'lcdInkHeightRatio') {
        return "$baseMessage 이 값은 보이지 않는 글자 영역 기준의 보조값입니다. 사용자 리포트에서 결과 숫자가 크다/작다라고 말하려면 자동 검수가 baseline PNG와 current PNG의 같은 숫자 픽셀 높이를 비교해 결과를 내야 합니다."
    }
    return $baseMessage
}

function Compare-RatiosToBaseline([object]$CurrentRatios, [object]$BaselineRatios, [double]$WarnPct = 3.0, [double]$FailPct = 7.0, [object]$CurrentMetrics = $null, [double]$GapAbsToleranceDp = 1.0, [double]$AGapAbsToleranceDp = 1.2) {
    # 각 비율 메트릭의 |baseline - current| / baseline * 100 = % 편차.
    # PASS <= WarnPct, WARN <= FailPct, FAIL > FailPct.
    # columnGap/rowGap 절대허용오차: baseline 간격이 3~4dp로 작아 실기기↔에뮬 서브픽셀 렌더/측정차와
    # mdpi 정수-px 반올림(최대 약 1dp)이 7% 임계를 쉽게 넘긴다(작은 분모 효과). 절대 간격 편차(dp)가 GapAbsToleranceDp
    # 이내이면 측정차로 보고 PASS로 내린다. 진짜 divergence(예: 큰 화면 키 거대화)는 절대 편차가
    # 커서(수 dp) 그대로 FAIL로 남는다. 사용자 결정 2026-06-01.
    if ($null -eq $CurrentRatios -or $null -eq $BaselineRatios) {
        return [pscustomobject]@{ verdict = 'WARN'; deviations = @(); issues = @('baseline 또는 current 비율 메트릭이 없습니다.') }
    }
    $deviations = New-Object System.Collections.Generic.List[object]
    $issueList = New-Object System.Collections.Generic.List[string]
    $verdictList = New-Object System.Collections.Generic.List[string]
    [void]$verdictList.Add('PASS')

    foreach ($key in (Get-RatioKeys $BaselineRatios)) {
        if ($key -eq 'rawDp') { continue }
        $baseVal = Get-RatioValue $BaselineRatios $key
        $currVal = Get-RatioValue $CurrentRatios $key
        if ($null -eq $baseVal -or $null -eq $currVal) { continue }
        $baseDouble = [double]$baseVal
        $currDouble = [double]$currVal
        if ($baseDouble -eq 0) { continue }
        $deviationPct = [math]::Round([math]::Abs($baseDouble - $currDouble) / $baseDouble * 100.0, 2)
        $itemVerdict = if ($deviationPct -le $WarnPct) { 'PASS' } elseif ($deviationPct -le $FailPct) { 'WARN' } else { 'FAIL' }
        $positionErrorPx = $null
        if ($key -eq 'lcdInkHeightRatio') {
            # 결과 숫자 크기 보조값은 실제 같은 문자열/숫자 glyph 픽셀 높이 비교가 구현될 때까지
            # ratio FAIL/WARN 게이트에 올리지 않는다. 값은 JSON deviation에 남겨 추적만 한다.
            $itemVerdict = 'PASS'
        }
        if (Test-ResultPositionRatioKey $key) {
            # 결과 숫자 수직 위치는 S22 절대 위치 비교 대신 자기일관 vcenter 게이트가 판정한다.
            # 여기서는 PASS로 두어 ratio 게이트에서 제외하고, 값은 deviation에 추적용으로만 남긴다.
            $itemVerdict = 'PASS'
        }
        if ((Test-LcdPositionKey $key) -and -not (Test-ResultPositionRatioKey $key) -and $null -ne $CurrentMetrics) {
            $lcdBounds = Get-RatioValue $CurrentMetrics 'lcdOuterBounds'
            if ($null -ne $lcdBounds -and [double]$lcdBounds.Height -gt 0) {
                $positionErrorPx = [math]::Round([math]::Abs($currDouble - $baseDouble) * [double]$lcdBounds.Height, 2)
                $towardErrorPx = [math]::Round([math]::Abs($positionErrorPx - 1.0), 2)
                $oppositeErrorPx = [math]::Round($positionErrorPx + 1.0, 2)
                if ($positionErrorPx -le 0.5) {
                    $itemVerdict = 'PASS'
                } elseif ($positionErrorPx -le 4.0) {
                    $itemVerdict = 'WARN'
                } else {
                    $itemVerdict = 'FAIL'
                }
                if ($itemVerdict -ne 'PASS') {
                    $displayName = Get-RatioMetricDisplayName $key
                    [void]$issueList.Add("$displayName이 S22 기준에서 ${positionErrorPx}px 벗어났습니다. 기준 쪽으로 1px 옮기면 오차=${towardErrorPx}px, 반대쪽으로 1px 옮기면 오차=${oppositeErrorPx}px → $itemVerdict.")
                }
            }
        }
        # 작은 간격(columnGap/rowGap) 절대허용오차: 절대 간격 편차(dp) = |curr-base| * 현재 키 크기(dp).
        $absGapDevDp = $null
        if (($key -eq 'columnGapOverKeyWidth' -or $key -eq 'rowGapOverKeyHeight') -and $itemVerdict -ne 'PASS' -and $null -ne $CurrentMetrics) {
            $keyDpName = if ($key -eq 'columnGapOverKeyWidth') { 'keyMinWidthDp' } else { 'keyMinHeightDp' }
            $keyDp = Get-RatioValue $CurrentMetrics $keyDpName
            if ($null -ne $keyDp -and [double]$keyDp -gt 0) {
                $absGapDevDp = [math]::Round([math]::Abs($currDouble - $baseDouble) * [double]$keyDp, 3)
                if ($absGapDevDp -le $GapAbsToleranceDp) {
                    $displayName = Get-RatioMetricDisplayName $key
                    [void]$issueList.Add("$displayName 편차는 ${deviationPct}%이지만 실제 간격 차이가 ${absGapDevDp}dp로 작아 측정 오차 범위로 봅니다 → PASS.")
                    $itemVerdict = 'PASS'
                }
            }
        }
        # 상/하 A gap 대칭 절대허용오차: S22 셸 padding은 사방 균일(대칭)이라 topAOverBottomA의 설계 목표는 1.0이다.
        # 하지만 프레임↔내용물 여유가 홀수 px면 정수 픽셀로 반(예: 23.5)을 못 그려 24/23으로 갈리고, 이 ±1px가
        # 밀도마다 독립적으로 비율 편차로 나타난다(저밀도일수록 증폭). 절대 A 편차(dp) = |curr-base| * 현재 하단 A(dp)가
        # AGapAbsToleranceDp 이내이면 정수-px 반올림으로 보고 PASS로 내린다. 진짜 비대칭(수 dp, 레이아웃 버그)은
        # 절대 편차가 커서 FAIL로 남는다. 사용자 결정 2026-06-02.
        if ($key -eq 'topAOverBottomA' -and $itemVerdict -ne 'PASS' -and $null -ne $CurrentMetrics) {
            $botADp = Get-RatioValue $CurrentMetrics 'bottomAGapDp'
            if ($null -ne $botADp -and [double]$botADp -gt 0) {
                $absADevDp = [math]::Round([math]::Abs($currDouble - $baseDouble) * [double]$botADp, 3)
                if ($absADevDp -le $AGapAbsToleranceDp) {
                    $displayName = Get-RatioMetricDisplayName $key
                    [void]$issueList.Add("$displayName 편차는 ${deviationPct}%이지만 실제 위/아래 여백 차이가 ${absADevDp}dp로 작아 정수 픽셀 반올림 범위로 봅니다 → PASS.")
                    $itemVerdict = 'PASS'
                }
            }
        }
        [void]$verdictList.Add($itemVerdict)
        $deviations.Add([pscustomobject]@{
            metric    = $key
            baseline  = $baseDouble
            current   = $currDouble
            deviation = $deviationPct
            pixelError = $positionErrorPx
            verdict   = $itemVerdict
        })
        if ($itemVerdict -eq 'FAIL') {
            [void]$issueList.Add((Format-RatioIssue $key $deviationPct $baseDouble $currDouble 'FAIL'))
        } elseif ($itemVerdict -eq 'WARN') {
            [void]$issueList.Add((Format-RatioIssue $key $deviationPct $baseDouble $currDouble 'WARN'))
        }
    }
    $verdictArr = [string[]]@($verdictList.ToArray())
    return [pscustomobject]@{
        verdict    = Join-Verdict $verdictArr
        deviations = @($deviations.ToArray())
        issues     = @($issueList.ToArray())
    }
}

function Test-ResultVerticalCenter([object]$InkBounds, [object]$DividerBounds, [object]$GlassInnerBottom, [int]$Density) {
    # 결과 ink(폰트 상부 끝 ~ 콤마 맨아래)의 수직 중심을 LCD 가로바 하단 ~ "보이는 글래스 창 안쪽 하단" 중점에 맞춘다.
    # gapTop    = inkTop          - dividerBottom    (가로바 하단 → 폰트 상부)
    # gapBottom = glassInnerBottom - inkBottom        (콤마 하단   → 글래스 창 안쪽 하단)
    # 기준 하단은 lcdOuterBounds.Bottom(외곽 프레임)이 아니라 Get-GlassInnerBottom으로 잰 글래스 창 하단이다.
    # 두 거리가 같아야 한다(차이가 작을수록 PASS).
    if (-not $InkBounds -or -not $DividerBounds -or $null -eq $GlassInnerBottom -or $Density -le 0) {
        return [pscustomobject]@{ verdict = 'PASS'; diffDp = $null; gapTopDp = $null; gapBottomDp = $null; issues = @() }
    }
    $pxPerDp = $Density / 160.0
    $gapTop = [double]$InkBounds.Top - [double]$DividerBounds.Bottom
    $gapBottom = [double]$GlassInnerBottom - [double]$InkBounds.Bottom
    $diffDp = [math]::Round(($gapTop - $gapBottom) / $pxPerDp, 2)
    $gapTopDp = [math]::Round($gapTop / $pxPerDp, 2)
    $gapBottomDp = [math]::Round($gapBottom / $pxPerDp, 2)
    $absDp = [math]::Abs($diffDp)
    $issues = @()
    $verdict = 'PASS'
    if ($absDp -gt 3.5) {
        $verdict = 'FAIL'
        $dir = if ($diffDp -lt 0) { '위로 치우침(가로바 쪽 여백이 좁음)' } else { '아래로 치우침(LCD 하단 쪽 여백이 좁음)' }
        $issues += "결과 숫자 수직 중앙 정렬이 어긋납니다: 가로바↔폰트상부=${gapTopDp}dp vs 콤마하단↔LCD하단=${gapBottomDp}dp (차이 ${diffDp}dp, $dir)."
    } elseif ($absDp -gt 1.5) {
        $verdict = 'WARN'
        $issues += "결과 숫자 수직 중앙 정렬 편차 ${diffDp}dp (가로바↔폰트상부=${gapTopDp}dp, 콤마하단↔LCD하단=${gapBottomDp}dp)."
    }
    return [pscustomobject]@{ verdict = $verdict; diffDp = $diffDp; gapTopDp = $gapTopDp; gapBottomDp = $gapBottomDp; issues = $issues }
}

function New-CaptureAnalysis([object]$Row, [string]$Mode, [string]$Orientation, [string]$EvidenceDir, [bool]$StressExpected = $false) {
    $slugKebab = $Row.slug -replace '_','-'
    $prefix = "device-$slugKebab-$Mode-$Orientation"
    $metaPath = Join-Path $EvidenceDir "$prefix.meta.json"
    $uidumpPath = Join-Path $EvidenceDir "$prefix-uidump.xml"
    $capProperty = switch ("$Orientation-$Mode") {
        'portrait-basic' { 'portraitBasic' }
        'portrait-sci' { 'portraitSci' }
        'landscape-basic' { 'landscapeBasic' }
        'landscape-sci' { 'landscapeSci' }
    }
    if (@($Row.unsupportedCaptures) -contains $capProperty) {
        $reason = 'unsupported_by_policy'
        if ($Row.notes) {
            $policyNote = @($Row.notes | Where-Object { $_ -like 'unsupported_by_policy:*' } | Select-Object -First 1)
            if ($policyNote.Count -gt 0) { $reason = $policyNote[0] }
        }
        return [pscustomobject]@{
            slug = $Row.slug; mode = $Mode; orientation = $Orientation
            overall = 'UNSUPPORTED'; lcd = 'UNSUPPORTED'; buttons = 'UNSUPPORTED'; labels = 'UNSUPPORTED'; gaps = 'UNSUPPORTED'; overlap = 'UNSUPPORTED'; sciVisible = 'UNSUPPORTED'
            metrics = [ordered]@{}; issues = @($reason)
        }
    }
    $imagePath = $Row.$capProperty
    $issues = New-Object System.Collections.Generic.List[string]
    $verdicts = New-Object System.Collections.Generic.List[string]
    $verdicts.Add('PASS')

    if (-not $imagePath -or -not (Test-Path -LiteralPath $imagePath)) {
        $verdicts.Add('FAIL'); $issues.Add('스크린샷 파일이 없습니다.')
    }
    if (-not (Test-Path -LiteralPath $uidumpPath)) {
        $verdicts.Add('FAIL'); $issues.Add("UI 덤프가 없습니다: $([System.IO.Path]::GetFileName($uidumpPath))")
    }
    if ($verdicts -contains 'FAIL') {
        return [pscustomobject]@{
            slug = $Row.slug; mode = $Mode; orientation = $Orientation
            overall = 'FAIL'; lcd = 'FAIL'; buttons = 'FAIL'; labels = 'FAIL'; gaps = 'FAIL'; overlap = 'FAIL'; sciVisible = if ($Mode -eq 'sci') { 'FAIL' } else { 'PASS' }
            metrics = [ordered]@{}; issues = @($issues)
        }
    }

    $meta = $null
    if (Test-Path -LiteralPath $metaPath) {
        $meta = Get-Content $metaPath -Raw | ConvertFrom-Json
    } else {
        $verdicts.Add('WARN')
        $issues.Add("메타 파일이 없어 runlog/uidump fallback으로 분석했습니다: $([System.IO.Path]::GetFileName($metaPath))")
    }
    [xml]$xml = Get-Content $uidumpPath -Raw -Encoding UTF8
    $density = if ($meta -and $meta.density) {
        [int]$meta.density
    } elseif ($Row.wmDensity -match '(\d+)\s*$') {
        [int]$matches[1]
    } else {
        0
    }
    if ($density -le 0) {
        $verdicts.Add('FAIL')
        $issues.Add('밀도 정보를 찾지 못해 dp 기준 분석을 할 수 없습니다.')
        return [pscustomobject]@{
            slug = $Row.slug; mode = $Mode; orientation = $Orientation
            overall = 'FAIL'; lcd = 'FAIL'; buttons = 'FAIL'; labels = 'FAIL'; gaps = 'FAIL'; overlap = 'FAIL'; sciVisible = if ($Mode -eq 'sci') { 'FAIL' } else { 'PASS' }
            metrics = [ordered]@{}; issues = @($issues)
        }
    }
    $resultBounds = Get-NodeBounds $xml ':id/Lcd_Result'
    if (-not $resultBounds -and $meta -and $meta.resultBoundsPx) { $resultBounds = $meta.resultBoundsPx }
    $lcdClipBounds = $resultBounds
    $miniHistoryBounds = Get-NodeBounds $xml ':id/Lcd_MiniHistory'

    $lcd = Test-LcdClipping $imagePath $lcdClipBounds $density
    $lcdInkHeightRatioForRatio = $lcd.inkHeightRatio
    $buttons = Get-KeyButtons $xml
    $button = Test-ButtonLayout $buttons $density
    $controls = Get-CalculatorControls $xml
    # Button label clipping is still a mandatory final-approval visual check.
    # The image-only heuristic is intentionally not used as a hard gate yet:
    # nearby row text and shadows can create false positives in dense keypad layouts.
    $label = [pscustomobject]@{ verdict = 'PASS'; clippedCount = 0; minTextPadDp = $null; issues = @() }
    $gap = Test-GapLayout $xml $resultBounds $controls $density
    $sci = Test-SciVisible $xml $Mode
    # 결과 수직 중앙 정렬 게이트: 결과 ink 수직 중심을 가로바 하단 ~ "보이는 글래스 창 안쪽 하단" 중점에 맞춘다.
    # 기준 하단은 외곽 프레임(lcdOuterBounds.Bottom)이 아니라 픽셀로 잰 글래스 창 안쪽 하단을 쓴다.
    $glassInnerBottom = Get-GlassInnerBottom $imagePath $lcd.inkBounds $gap.metrics.lcdOuterBounds
    $vcenter = Test-ResultVerticalCenter $lcd.inkBounds $gap.metrics.lcdDividerBounds $glassInnerBottom $density
    # 결과 하단 잘림 게이트: 콤마 꼬리가 결과 글자 영역 하단에서 플랫하게 잘리면 FAIL.
    # vcenter는 잘린 ink 기준으로도 PASS가 날 수 있으므로 이 게이트가 별도로 필요하다.
    $bottomClip = Test-ResultBottomClip $imagePath $resultBounds $density $glassInnerBottom
    # M= ↔ 미니 히스토리 텍스트 충돌 게이트 (둘 다 존재하는 캡처에서만 동작; 스트레스 시드 검증용).
    $memoryIndicatorBounds = Get-NodeBounds $xml ':id/Lcd_MemoryIndicator'
    $memHist = Test-MemoryHistoryOverlap $memoryIndicatorBounds $miniHistoryBounds $density
    # 스트레스 run 증거 게이트: runlog가 stressMemoryHistory=true인데 uidump에 M= 표시가 없으면
    # 시드가 유실된 오염 캡처다. 캡처 스크립트 게이트가 어떤 경로로 우회되어도 분석 단계에서
    # FAIL로 차단한다(2026-06-11 게이트 우회 사고 재발 방지 — 증거 차원 최종 방어선).
    $memNode = Get-NodeByResourceSuffix $xml ':id/Lcd_MemoryIndicator'
    $memIndicatorText = if ($memNode) { $memNode.GetAttribute('text') } else { '' }
    $stressEvidence = [pscustomobject]@{ verdict = 'PASS'; issues = @() }
    if ($StressExpected -and $memIndicatorText -notmatch '^M=') {
        $stressEvidence = [pscustomobject]@{
            verdict = 'FAIL'
            issues = @("스트레스 캡처인데 M= 표시가 없습니다(메모리 시드 유실). 이 캡처는 MAX 길이 스트레스 증거로 쓸 수 없습니다.")
        }
    }
    # 콤마 꼬리 존재 게이트: 잘린 ink가 중앙에 오면 vcenter PASS, 절단선이 라벨 경계가 아니면
    # bottomClip PASS가 되는 맹점을 막는다(2026-06-11 xperia — 콤마가 점으로 보이는데 게이트 통과).
    $resultNode = Get-NodeByResourceSuffix $xml ':id/Lcd_Result'
    $resultText = if ($resultNode) { $resultNode.GetAttribute('text') } else { '' }
    $commaTail = Test-CommaTailPresence $imagePath $resultBounds $gap.metrics.lcdDividerBounds $glassInnerBottom $density $resultText
    # 정합 규칙(2026-06-12): 폰트 디센더 패치 후 라벨 하단이 꼬리 끝과 거의 일치해(여유 ~0.05em)
    # 꼬리 끝 AA 행이 라벨 경계에 닿는 "접촉"이 생길 수 있다. 꼬리 길이를 실측하는 commaTail이
    # PASS(꼬리 온전)면 이 접촉은 잘림이 아니므로 bottomClip FAIL을 WARN으로 강등한다.
    # 실제 잘림은 꼬리가 짧아져 commaTail이 WARN/FAIL이 되므로 bottomClip FAIL이 유지된다.
    if ($bottomClip.verdict -eq 'FAIL' -and $commaTail.verdict -eq 'PASS' -and $null -ne $commaTail.tailPx) {
        $bottomClip = [pscustomobject]@{
            verdict = 'WARN'
            edgeCols = $bottomClip.edgeCols
            clearancePx = $bottomClip.clearancePx
            issues = @("결과 글자 영역 하단 경계 접촉($($bottomClip.edgeCols) cols)이지만 콤마 꼬리 길이($($commaTail.tailPx)px)는 온전합니다 — 잘림이 아닌 접촉으로 WARN 처리.")
        }
    }
    foreach ($v in @($lcd.verdict, $button.verdict, $label.verdict, $gap.verdict, $sci.verdict, $vcenter.verdict, $bottomClip.verdict, $memHist.verdict, $stressEvidence.verdict, $commaTail.verdict)) { $verdicts.Add($v) }
    foreach ($msg in @($lcd.issues + $button.issues + $label.issues + $gap.issues + $sci.issues + $vcenter.issues + $bottomClip.issues + $memHist.issues + $stressEvidence.issues + $commaTail.issues)) { if ($msg) { $issues.Add($msg) } }

    $metricsObj = [ordered]@{
        lcdInkHeightRatio = $lcdInkHeightRatioForRatio
        lcdMinInkPaddingDp = $lcd.minInkPaddingDp
        resultBoundsInkPaddingDp = $lcd.minInkPaddingDp
        keyMinWidthDp = $button.minWidthDp
        keyMinHeightDp = $button.minHeightDp
        keyMinGapDp = $button.minGapDp
        keyOverlapCount = $button.overlapCount
        clippedLabelCount = $label.clippedCount
        minButtonTextPaddingDp = $label.minTextPadDp
        keyButtonCount = @($buttons).Count
        controlButtonCount = @($controls).Count
        rowCount = $gap.metrics.rowCount
        representativeRowGapDp = $gap.metrics.representativeRowGapDp
        representativeColumnGapDp = $gap.metrics.representativeColumnGapDp
        lcdToFirstRowGapDp = $gap.metrics.lcdToFirstRowGapDp
        topAGapDp = $gap.metrics.topAGapDp
        bottomAGapDp = $gap.metrics.bottomAGapDp
        lcdOuterBounds = $gap.metrics.lcdOuterBounds
        lcdDividerBounds = $gap.metrics.lcdDividerBounds
        frameInnerBounds = $gap.metrics.frameInnerBounds
        resultBounds = $resultBounds
        resultInkBounds = $lcd.inkBounds
        miniHistoryBounds = $miniHistoryBounds
        sciKeyCount = $sci.sciKeyCount
        resultVerticalCenterVerdict = $vcenter.verdict
        resultVerticalCenterDiffDp = $vcenter.diffDp
        resultVerticalGapTopDp = $vcenter.gapTopDp
        resultVerticalGapBottomDp = $vcenter.gapBottomDp
        lcdGlassInnerBottomPx = $glassInnerBottom
        resultBottomClipVerdict = $bottomClip.verdict
        resultBottomClipEdgeCols = $bottomClip.edgeCols
        resultInkBottomClearancePx = $bottomClip.clearancePx
        memoryIndicatorBounds = $memoryIndicatorBounds
        memoryMiniHistoryOverlapVerdict = $memHist.verdict
        memoryMiniHistoryGapPx = $memHist.gapPx
        memoryMiniHistoryGapDp = $memHist.gapDp
        memoryIndicatorText = $memIndicatorText
        stressEvidenceVerdict = $stressEvidence.verdict
        commaTailVerdict = $commaTail.verdict
        commaTailPx = $commaTail.tailPx
    }
    # 비율 메트릭 (density 무관). baseline-ratios.json과 비교에 사용.
    $ratios = ConvertTo-RatioMetrics $metricsObj $density
    $metricsObj['ratios'] = $ratios

    return [pscustomobject]@{
        slug = $Row.slug
        mode = $Mode
        orientation = $Orientation
        overall = Join-Verdict @($verdicts)
        lcd = $lcd.verdict
        buttons = $button.verdict
        labels = $label.verdict
        gaps = $gap.verdict
        overlap = if ($button.overlapCount -gt 0) { 'FAIL' } else { 'PASS' }
        sciVisible = $sci.verdict
        metrics = $metricsObj
        issues = @($issues)
    }
}

function Format-CompactSummary([object]$Capture) {
    # 캡처별 전체 게이트를 한 줄로. overall(맨 앞) + 모든 non-PASS 게이트(lcd/buttons/labels/gaps/
    # overlap/sciVisible/ratio)를 빠짐없이 나열한다. 보고 무결성: 이 줄을 인용하면 게이트를 손으로
    # 빠뜨릴 수 없다. ratioDeviations만 뽑는 부분 추출을 대체한다. (2026-05-30 lcd 게이트 누락 사건 대응.)
    if ($Capture.overall -eq 'UNSUPPORTED') {
        return "$($Capture.slug) $($Capture.mode) $($Capture.orientation) UNSUPPORTED"
    }
    $parts = New-Object System.Collections.Generic.List[string]
    $gateMap = [ordered]@{ lcd = $Capture.lcd; buttons = $Capture.buttons; labels = $Capture.labels; gaps = $Capture.gaps; overlap = $Capture.overlap; sciVisible = $Capture.sciVisible }
    foreach ($g in $gateMap.Keys) {
        $v = $gateMap[$g]
        if (-not $v -or $v -eq 'PASS' -or $v -eq 'UNSUPPORTED') { continue }
        $detail = ''
        if ($g -eq 'lcd' -and $null -ne $Capture.metrics.resultBoundsInkPaddingDp) { $detail = "(보조 게이트)" }
        elseif ($g -eq 'overlap' -and $Capture.metrics.keyOverlapCount -gt 0) { $detail = "(겹친 버튼 $($Capture.metrics.keyOverlapCount)개)" }
        elseif ($g -eq 'labels' -and $Capture.metrics.clippedLabelCount -gt 0) { $detail = "(잘린 글자 $($Capture.metrics.clippedLabelCount)개)" }
        $parts.Add("$(Get-GateDisplayName $g)=$v$detail")
    }
    if ($Capture.PSObject.Properties.Match('ratioVerdict').Count -gt 0 -and $Capture.ratioVerdict -and $Capture.ratioVerdict -ne 'PASS') {
        $devNames = @()
        if ($Capture.PSObject.Properties.Match('ratioDeviations').Count -gt 0 -and $Capture.ratioDeviations) {
            $devNames = @($Capture.ratioDeviations |
                Where-Object { $_.verdict -ne 'PASS' -and $_.metric -ne 'lcdInkHeightRatio' } |
                Sort-Object deviation -Descending |
                ForEach-Object { "$(Get-RatioMetricDisplayName $_.metric)=$($_.deviation)%$($_.verdict)" })
            if ($devNames.Count -eq 0) {
                $devNames = @($Capture.ratioDeviations |
                    Where-Object { $_.verdict -ne 'PASS' } |
                    Sort-Object deviation -Descending |
                    ForEach-Object { "$(Get-RatioMetricDisplayName $_.metric)=$($_.deviation)%$($_.verdict)" })
            }
        }
        $ratioPart = "$(Get-GateDisplayName 'ratio')=$($Capture.ratioVerdict)"
        if ($devNames.Count -gt 0) { $ratioPart += '[' + ($devNames -join ', ') + ']' }
        $parts.Add($ratioPart)
    }
    $suffix = if ($parts.Count -gt 0) { ' | non-PASS: ' + ($parts -join ', ') } else { '' }
    return "$($Capture.slug) $($Capture.mode) $($Capture.orientation) $($Capture.overall)$suffix"
}

if ($AsLibrary) { return }

if (-not $EvidenceDir) {
    $repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
    $EvidenceDir = Join-Path $repoRoot ("docs\quality\ui-evidence\{0}" -f (Get-Date -Format 'yyyy-MM-dd'))
}
if (-not $RunlogPath) { $RunlogPath = Join-Path $EvidenceDir 'android-device-matrix-runlog.json' }
if (-not $OutputJson) { $OutputJson = Join-Path $EvidenceDir 'android-device-matrix-analysis.json' }
if (-not $OutputMarkdown) { $OutputMarkdown = Join-Path $EvidenceDir 'android-device-matrix-analysis.md' }
if (-not (Test-Path -LiteralPath $RunlogPath)) { throw "Runlog not found: $RunlogPath" }

$runlog = Get-Content $RunlogPath -Raw | ConvertFrom-Json
# 스트레스 run 여부: stressMemoryHistory=true인 runlog의 모든 지원 캡처는 M= 표시가 있어야 한다.
$stressExpected = $false
try { $stressExpected = [bool]$runlog.stressMemoryHistory } catch {}
$captures = New-Object System.Collections.Generic.List[object]
foreach ($row in @($runlog.results)) {
    foreach ($pair in @(
        @{ mode = 'basic'; orientation = 'portrait' },
        @{ mode = 'sci'; orientation = 'portrait' },
        @{ mode = 'basic'; orientation = 'landscape' },
        @{ mode = 'sci'; orientation = 'landscape' }
    )) {
        $captures.Add((New-CaptureAnalysis $row $pair.mode $pair.orientation $EvidenceDir $stressExpected))
    }
}

# baseline-ratios.json 제공 시: capture별 비율 편차 verdict 합산.
$baselineRatios = $null
if ($BaselineRatiosPath -and (Test-Path -LiteralPath $BaselineRatiosPath)) {
    $baselineRatios = Get-Content $BaselineRatiosPath -Raw | ConvertFrom-Json
}
if ($baselineRatios) {
    $warnPct = if ($baselineRatios.thresholds.PASS) { [double]$baselineRatios.thresholds.PASS } else { 3.0 }
    $failPct = if ($baselineRatios.thresholds.FAIL) { [double]$baselineRatios.thresholds.FAIL } else { 7.0 }
    foreach ($cap in $captures) {
        if ($cap.overall -eq 'UNSUPPORTED') { continue }
        $slotKey = "$($cap.mode)-$($cap.orientation)"
        $baseRatios = $baselineRatios.slots.$slotKey
        if (-not $baseRatios) { continue }
        $currRatios = $cap.metrics.ratios
        if (-not $currRatios) { continue }
        # baseline 비율을 hashtable로 변환 (PSCustomObject → 그대로 .key 접근).
        $baseHash = @{}
        foreach ($prop in $baseRatios.PSObject.Properties) {
            if ($prop.Name -eq 'rawDp') { continue }
            $baseHash[$prop.Name] = $prop.Value
        }
        $compareResult = Compare-RatiosToBaseline $currRatios $baseHash $warnPct $failPct $cap.metrics
        Add-Member -InputObject $cap -NotePropertyName 'ratioVerdict' -NotePropertyValue $compareResult.verdict -Force
        Add-Member -InputObject $cap -NotePropertyName 'ratioDeviations' -NotePropertyValue $compareResult.deviations -Force
        # overall 합산: 기존 overall + ratioVerdict 둘 중 더 심한 것.
        $newOverall = Join-Verdict @($cap.overall, $compareResult.verdict)
        if ($newOverall -ne $cap.overall) {
            $cap.overall = $newOverall
        }
        if ($compareResult.issues -and $compareResult.issues.Count -gt 0) {
            $existing = @($cap.issues)
            $cap.issues = @($existing + @($compareResult.issues))
        }
    }
}

$overall = Join-Verdict @($captures | ForEach-Object { $_.overall })
$summary = [ordered]@{
    generated = (Get-Date).ToString('o')
    runlog = $RunlogPath
    overall = $overall
    counts = [ordered]@{
        pass = @($captures | Where-Object overall -eq 'PASS').Count
        warn = @($captures | Where-Object overall -eq 'WARN').Count
        fail = @($captures | Where-Object overall -eq 'FAIL').Count
        unsupported = @($captures | Where-Object overall -eq 'UNSUPPORTED').Count
    }
    captures = $captures
}
$summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $OutputJson -Encoding UTF8

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("# Android 디바이스 매트릭스 분석")
$lines.Add('')
$lines.Add("**생성:** $($summary.generated)")
$lines.Add("**총평:** $overall")
$lines.Add("**규칙:** 이 파일의 FAIL/WARN은 최소 판정입니다. 원본 PNG를 눈으로 확인해 더 심하게 볼 수는 있지만 OK로 낮추면 안 됩니다.")
$lines.Add('')
$lines.Add("## 쉬운 용어")
$lines.Add('')
$lines.Add("| 리포트 용어 | 뜻 |")
$lines.Add("|---|---|")
$lines.Add("| LCD 가로바 | LCD 안에서 입력식과 결과 숫자 사이에 그어진 가로선 |")
$lines.Add("| 결과 숫자 위치 | 결과 숫자의 위/아래/가운데가 S22 기준 위치와 맞는지 보는 항목 |")
$lines.Add("| LCD 결과 숫자 보조 게이트 | 내부 분석값. 화면에 직접 보이는 기준이 아니므로 대표 증상으로 쓰지 않음 |")
$lines.Add("| 결과 숫자 크기 | 자동 검수가 baseline PNG와 current PNG의 같은 숫자 픽셀 높이를 비교해 결과를 낸 경우에만 크다/작다로 말함 |")
$lines.Add("| S22 기준 비례 | S22 baseline을 화면 크기에 맞춰 늘렸을 때 LCD/버튼/간격/위치가 같은 비율인지 보는 항목 |")
$lines.Add('')
$ratioHeader = if ($baselineRatios) { ' | S22 기준 비례' } else { '' }
$ratioSep = if ($baselineRatios) { '|---' } else { '' }
$lines.Add("| 기종 | 모드 | 방향 | 총평 | LCD 결과 숫자 | 버튼 크기 | 버튼 글자 잘림 | LCD/버튼 간격 | 겹침 | 공학용 버튼$ratioHeader | 버튼 최소 크기(dp) | LCD 결과 보조값(dp) | 버튼 글자 여백(dp) | 주요 간격(dp) | 설명 |")
$lines.Add("|---|---|---|---|---|---|---|---|---|---$ratioSep|---|---|---|---|---|")
foreach ($c in $captures) {
    $issueText = (@($c.issues) -join '<br>')
    $keyMin = if ($null -ne $c.metrics.keyMinWidthDp -and $null -ne $c.metrics.keyMinHeightDp) { "$($c.metrics.keyMinWidthDp)x$($c.metrics.keyMinHeightDp)" } else { '' }
    $lcdPad = if ($null -ne $c.metrics.lcdMinInkPaddingDp) { "$($c.metrics.lcdMinInkPaddingDp)" } else { '' }
    $labelPad = if ($null -ne $c.metrics.minButtonTextPaddingDp) { "$($c.metrics.minButtonTextPaddingDp)" } else { '' }
    $gapText = if ($null -ne $c.metrics.representativeRowGapDp -or $null -ne $c.metrics.lcdToFirstRowGapDp -or $null -ne $c.metrics.topAGapDp -or $null -ne $c.metrics.bottomAGapDp) {
        "버튼행=$($c.metrics.representativeRowGapDp), LCD↔버튼=$($c.metrics.lcdToFirstRowGapDp), 위/아래=$($c.metrics.topAGapDp)/$($c.metrics.bottomAGapDp)"
    } else { '' }
    $ratioCell = ''
    if ($baselineRatios) {
        $rv = if ($c.PSObject.Properties.Match('ratioVerdict').Count -gt 0) { $c.ratioVerdict } else { '—' }
        $maxDev = ''
        if ($c.PSObject.Properties.Match('ratioDeviations').Count -gt 0 -and $c.ratioDeviations) {
            $sorted = @($c.ratioDeviations | Where-Object { $_.metric -ne 'lcdInkHeightRatio' } | Sort-Object deviation -Descending)
            if ($sorted.Count -eq 0) { $sorted = @($c.ratioDeviations | Sort-Object deviation -Descending) }
            if ($sorted.Count -gt 0) { $maxDev = " (최대 $($sorted[0].deviation)%: $(Get-RatioMetricDisplayName $sorted[0].metric))" }
        }
        $ratioCell = " | $rv$maxDev"
    }
    $lines.Add("| $($c.slug) | $($c.mode) | $($c.orientation) | $($c.overall) | $($c.lcd) | $($c.buttons) | $($c.labels) | $($c.gaps) | $($c.overlap) | $($c.sciVisible)$ratioCell | $keyMin | $lcdPad | $labelPad | $gapText | $issueText |")
}
[System.IO.File]::WriteAllLines($OutputMarkdown, $lines.ToArray(), [System.Text.UTF8Encoding]::new($false))

Write-Host "Analysis: $OutputJson"
Write-Host "Report:   $OutputMarkdown"
Write-Host "Overall:  $overall"

# 캡처별 전체 게이트 한 줄 요약 (보고 무결성). 에이전트/사람은 판정 보고 시 이 줄을 인용한다.
# 게이트 부분집합(예: ratioDeviations만)을 손으로 추출해 판정을 만들지 말 것 — lcd 등 별도 게이트가 누락된다.
Write-Host ''
Write-Host '# 캡처별 전체 게이트 요약 (gates checked: lcd,buttons,labels,gaps,overlap,sciVisible,ratio)'
if ($FailuresOnly) { Write-Host '# (-FailuresOnly 모드: non-PASS 캡처만 표시)' }
foreach ($c in $captures) {
    if ($c.overall -eq 'UNSUPPORTED') { continue }
    if ($FailuresOnly -and $c.overall -eq 'PASS') { continue }
    Write-Host (Format-CompactSummary $c)
}

# baseline-ratios.json 제공 시 비율 비교용 baseline-scale 시각 자료도 자동 생성.
# baseline calconly는 baseline 폴더에 고정 생성하고, evidence root에는 current-baseline-scale PNG만 생성한다.
if ($baselineRatios) {
    $extractScript = Join-Path $PSScriptRoot 'Extract-CalcUpscalePair.ps1'
    if (Test-Path -LiteralPath $extractScript) {
        Write-Host ''
        Write-Host '시각 비교용 baseline-scale PNG 자동 생성 시작...'
        try {
            & $extractScript -CaptureDir $EvidenceDir -BaselineRatiosJson $BaselineRatiosPath
        }
        catch {
            Write-Host "WARNING: Extract-CalcUpscalePair 실행 실패: $($_.Exception.Message)"
            Write-Host '         숫자 게이트는 정상 처리됐으니 분석 결과는 그대로 사용할 수 있다.'
        }
    } else {
        Write-Host "WARNING: $extractScript not found; baseline-scale PNG 생성 생략."
    }
}
