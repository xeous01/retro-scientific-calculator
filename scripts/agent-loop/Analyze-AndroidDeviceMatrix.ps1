[CmdletBinding()]
param(
    [string]$EvidenceDir,
    [string]$RunlogPath,
    [string]$OutputJson,
    [string]$OutputMarkdown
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
    if ($minWidthDp -lt 44 -or $minHeightDp -lt 44) {
        $verdicts.Add('FAIL')
        $issues.Add("키 최소 크기가 44dp 미만입니다: 가로=${minWidthDp}dp 세로=${minHeightDp}dp.")
    } elseif ($minWidthDp -lt 48 -or $minHeightDp -lt 48) {
        $verdicts.Add('WARN')
        $issues.Add("키 최소 크기가 권장 48dp 미만입니다: 가로=${minWidthDp}dp 세로=${minHeightDp}dp.")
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
    if ($null -ne $minGapDp) {
        if ($minGapDp -lt 2) {
            $verdicts.Add('FAIL')
            $issues.Add("키 간격이 2dp 미만입니다: ${minGapDp}dp.")
        } elseif ($minGapDp -lt 4) {
            $verdicts.Add('WARN')
            $issues.Add("키 간격이 좁습니다: ${minGapDp}dp.")
        }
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

function Test-LcdClipping([string]$ImagePath, [object]$ResultBounds, [int]$Density) {
    $issues = New-Object System.Collections.Generic.List[string]
    $verdicts = New-Object System.Collections.Generic.List[string]
    $verdicts.Add('PASS')
    $ink = Get-InkBounds $ImagePath $ResultBounds
    if (-not $ink) {
        return [pscustomobject]@{ verdict = 'WARN'; inkHeightRatio = $null; minInkPaddingDp = $null; issues = @('스크린샷 크롭에서 LCD 결과 텍스트 잉크를 검출하지 못했습니다.') }
    }
    if ($ink.inkAreaRatio -gt 0.35) {
        return [pscustomobject]@{ verdict = 'WARN'; inkHeightRatio = $null; minInkPaddingDp = $null; issues = @("LCD 배경과 텍스트를 안정적으로 분리하지 못했습니다; 잉크 면적비=$($ink.inkAreaRatio).") }
    }

    $minPadPx = @($ink.paddingLeft, $ink.paddingRight, $ink.paddingTop, $ink.paddingBottom) | Measure-Object -Minimum | Select-Object -ExpandProperty Minimum
    $minPadDp = Convert-PxToDp $minPadPx $Density
    $heightRatio = [math]::Round($ink.height / [double]$ink.areaHeight, 3)
    if ($minPadDp -lt 2) {
        $verdicts.Add('FAIL')
        $issues.Add("LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=${minPadDp}dp.")
    } elseif ($minPadDp -lt 4) {
        $verdicts.Add('WARN')
        $issues.Add("LCD 결과 텍스트 패딩이 좁습니다: ${minPadDp}dp.")
    }
    if ($heightRatio -gt 0.9) {
        $verdicts.Add('FAIL')
        $issues.Add("LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: ${heightRatio}.")
    } elseif ($heightRatio -gt 0.8) {
        $verdicts.Add('WARN')
        $issues.Add("LCD 결과 텍스트가 결과 영역 높이의 80%를 초과합니다: ${heightRatio}.")
    }
    return [pscustomobject]@{
        verdict = Join-Verdict @($verdicts)
        inkHeightRatio = $heightRatio
        minInkPaddingDp = $minPadDp
        issues = @($issues)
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

function New-CaptureAnalysis([object]$Row, [string]$Mode, [string]$Orientation, [string]$EvidenceDir) {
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
            overall = 'UNSUPPORTED'; lcd = 'UNSUPPORTED'; buttons = 'UNSUPPORTED'; overlap = 'UNSUPPORTED'; sciVisible = 'UNSUPPORTED'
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
            overall = 'FAIL'; lcd = 'FAIL'; buttons = 'FAIL'; overlap = 'FAIL'; sciVisible = if ($Mode -eq 'sci') { 'FAIL' } else { 'PASS' }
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
            overall = 'FAIL'; lcd = 'FAIL'; buttons = 'FAIL'; overlap = 'FAIL'; sciVisible = if ($Mode -eq 'sci') { 'FAIL' } else { 'PASS' }
            metrics = [ordered]@{}; issues = @($issues)
        }
    }
    $resultBounds = Get-NodeBounds $xml ':id/Lcd_Result'
    if (-not $resultBounds -and $meta -and $meta.resultBoundsPx) { $resultBounds = $meta.resultBoundsPx }

    $lcd = Test-LcdClipping $imagePath $resultBounds $density
    $buttons = Get-KeyButtons $xml
    $button = Test-ButtonLayout $buttons $density
    $sci = Test-SciVisible $xml $Mode
    foreach ($v in @($lcd.verdict, $button.verdict, $sci.verdict)) { $verdicts.Add($v) }
    foreach ($msg in @($lcd.issues + $button.issues + $sci.issues)) { if ($msg) { $issues.Add($msg) } }

    return [pscustomobject]@{
        slug = $Row.slug
        mode = $Mode
        orientation = $Orientation
        overall = Join-Verdict @($verdicts)
        lcd = $lcd.verdict
        buttons = $button.verdict
        overlap = if ($button.overlapCount -gt 0) { 'FAIL' } else { 'PASS' }
        sciVisible = $sci.verdict
        metrics = [ordered]@{
            lcdInkHeightRatio = $lcd.inkHeightRatio
            lcdMinInkPaddingDp = $lcd.minInkPaddingDp
            keyMinWidthDp = $button.minWidthDp
            keyMinHeightDp = $button.minHeightDp
            keyMinGapDp = $button.minGapDp
            keyOverlapCount = $button.overlapCount
            keyButtonCount = @($buttons).Count
            sciKeyCount = $sci.sciKeyCount
        }
        issues = @($issues)
    }
}

if (-not $EvidenceDir) {
    $repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
    $EvidenceDir = Join-Path $repoRoot ("docs\quality\ui-evidence\{0}" -f (Get-Date -Format 'yyyy-MM-dd'))
}
if (-not $RunlogPath) { $RunlogPath = Join-Path $EvidenceDir 'android-device-matrix-runlog.json' }
if (-not $OutputJson) { $OutputJson = Join-Path $EvidenceDir 'android-device-matrix-analysis.json' }
if (-not $OutputMarkdown) { $OutputMarkdown = Join-Path $EvidenceDir 'android-device-matrix-analysis.md' }
if (-not (Test-Path -LiteralPath $RunlogPath)) { throw "Runlog not found: $RunlogPath" }

$runlog = Get-Content $RunlogPath -Raw | ConvertFrom-Json
$captures = New-Object System.Collections.Generic.List[object]
foreach ($row in @($runlog.results)) {
    foreach ($pair in @(
        @{ mode = 'basic'; orientation = 'portrait' },
        @{ mode = 'sci'; orientation = 'portrait' },
        @{ mode = 'basic'; orientation = 'landscape' },
        @{ mode = 'sci'; orientation = 'landscape' }
    )) {
        $captures.Add((New-CaptureAnalysis $row $pair.mode $pair.orientation $EvidenceDir))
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
$lines.Add("# Android 디바이스 매트릭스 숫자 분석")
$lines.Add('')
$lines.Add("**생성:** $($summary.generated)")
$lines.Add("**총평:** $overall")
$lines.Add("**규칙:** 이 파일의 FAIL/WARN은 심각도 하한입니다. 이후 시각 검토에서 더 올릴 수는 있지만 OK로 낮추면 안 됩니다.")
$lines.Add('')
$lines.Add('| 슬러그 | 모드 | 방향 | 총평 | LCD 클리핑 | 키 크기 | 겹침 | SCI+ 표시 | 키 최소(dp) | LCD 패딩(dp) | 이슈 |')
$lines.Add('|---|---|---|---|---|---|---|---|---|---|---|')
foreach ($c in $captures) {
    $issueText = (@($c.issues) -join '<br>')
    $keyMin = if ($null -ne $c.metrics.keyMinWidthDp -and $null -ne $c.metrics.keyMinHeightDp) { "$($c.metrics.keyMinWidthDp)x$($c.metrics.keyMinHeightDp)" } else { '' }
    $lcdPad = if ($null -ne $c.metrics.lcdMinInkPaddingDp) { "$($c.metrics.lcdMinInkPaddingDp)" } else { '' }
    $lines.Add("| $($c.slug) | $($c.mode) | $($c.orientation) | $($c.overall) | $($c.lcd) | $($c.buttons) | $($c.overlap) | $($c.sciVisible) | $keyMin | $lcdPad | $issueText |")
}
[System.IO.File]::WriteAllLines($OutputMarkdown, $lines.ToArray(), [System.Text.UTF8Encoding]::new($false))

Write-Host "Analysis: $OutputJson"
Write-Host "Report:   $OutputMarkdown"
Write-Host "Overall:  $overall"
