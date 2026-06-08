param(
    [Parameter(Mandatory = $true)]
    [string]$Slug,

    [ValidateSet('basic', 'sci')]
    [string]$Mode = 'basic',

    [ValidateSet('portrait', 'landscape')]
    [string]$Orientation = 'portrait',

    [string]$AnalysisPath = "docs/quality/ui-evidence/2026-06-06/android-device-matrix-analysis.json",

    [double]$TrustedGapToleranceDp = 1.2
)

$ErrorActionPreference = 'Stop'

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$verifyScript = Join-Path $PSScriptRoot 'Verify-LayoutSpec.ps1'
$snapshotPath = Join-Path $repoRoot 'tests\ScientificCalculator.Mobile.Tests\Layout\LayoutSpecSnapshot.json'

& $verifyScript | Out-Host

$snapshot = Get-Content -LiteralPath $snapshotPath -Raw | ConvertFrom-Json
$device = $snapshot.devices | Where-Object { $_.slug -eq $Slug } | Select-Object -First 1
if (-not $device) {
    throw "Layout Oracle 대상 slug를 찾지 못했다: $Slug"
}

$stateName = if ($Orientation -eq 'portrait') {
    if ($Mode -eq 'sci') { 'portraitSci' } else { 'portraitBasic' }
} else {
    if ($Mode -eq 'sci') { 'landscapeSci' } else { 'landscapeBasic' }
}

$state = $device.states | Where-Object { $_.state -eq $stateName } | Select-Object -First 1
if (-not $state) {
    throw "Layout Oracle 대상 state를 찾지 못했다: $Slug/$stateName"
}

$geometry = [ordered]@{
    viewportWidthDp = $state.viewportWidthDp
    viewportHeightDp = $state.viewportHeightDp
    scaleX = $state.scaleX
    scaleY = $state.scaleY
    scaleUniform = $state.scaleUniform
    displayHeightDp = $state.displayHeight
    representativeColumnGapDp = $state.keypadColumnGap
    representativeRowGapDp = $state.keypadRowGap
    lcdToFirstRowGapDp = $state.keypadRowGap
    topAGapDp = if ($Orientation -eq 'portrait') { $state.portraitAGap } else { $state.landscapeAGap }
    bottomAGapDp = if ($Orientation -eq 'portrait') { $state.portraitAGap } else { $state.landscapeAGap }
}

$trustedComparisons = @()
$advisoryComparisons = @()
$resolvedAnalysisPath = Join-Path $repoRoot $AnalysisPath
if (Test-Path -LiteralPath $resolvedAnalysisPath) {
    $analysis = Get-Content -LiteralPath $resolvedAnalysisPath -Raw | ConvertFrom-Json
    $capture = $analysis.captures |
        Where-Object { $_.slug -eq $Slug -and $_.mode -eq $Mode -and $_.orientation -eq $Orientation } |
        Select-Object -First 1

    if ($capture -and $capture.metrics) {
        $trustedPairs = @(
            @('representativeColumnGapDp', $geometry.representativeColumnGapDp),
            @('representativeRowGapDp', $geometry.representativeRowGapDp)
        )

        foreach ($pair in $trustedPairs) {
            $metric = $pair[0]
            $oracleValue = [double]$pair[1]
            $actualValue = [double]$capture.metrics.$metric
            $delta = [math]::Abs($actualValue - $oracleValue)
            $trustedComparisons += [ordered]@{
                metric = $metric
                actualDp = [math]::Round($actualValue, 6)
                oracleDp = [math]::Round($oracleValue, 6)
                deltaDp = [math]::Round($delta, 6)
                verdict = if ($delta -le $TrustedGapToleranceDp) { 'PASS' } else { 'FAIL' }
            }
        }

        foreach ($metric in @('lcdToFirstRowGapDp', 'topAGapDp', 'bottomAGapDp')) {
            $oracleValue = [double]$geometry.$metric
            $actualValue = [double]$capture.metrics.$metric
            $delta = [math]::Abs($actualValue - $oracleValue)
            $advisoryComparisons += [ordered]@{
                metric = $metric
                actualDp = [math]::Round($actualValue, 6)
                oracleDp = [math]::Round($oracleValue, 6)
                deltaDp = [math]::Round($delta, 6)
                verdict = 'ADVISORY'
            }
        }
    }
}

$trustedOverall = if ($state.unsupportedByPolicy) {
    'UNSUPPORTED'
} elseif ($trustedComparisons.Count -gt 0 -and (($trustedComparisons | Where-Object { $_.verdict -eq 'FAIL' }).Count -gt 0)) {
    'FAIL'
} else {
    'PASS'
}

$result = [ordered]@{
    schema = 1
    purpose = 'Tier 0 Geometry Oracle v1. Android PNG pixel evidence still requires Tier 1/2 capture.'
    slug = $Slug
    mode = $Mode
    orientation = $Orientation
    state = $stateName
    unsupportedByPolicy = $state.unsupportedByPolicy
    policyReason = $state.policyReason
    trustedOverall = $trustedOverall
    trustedGapToleranceDp = $TrustedGapToleranceDp
    geometry = $geometry
    trustedComparisons = $trustedComparisons
    advisoryComparisons = $advisoryComparisons
    limitations = @(
        'v1 trusted gate covers Column gap and representative Row C gap only.',
        'LCD-to-first-row C gap and A gap are reported as advisory until analyzer/layout coordinate residual is calibrated.',
        'Ink, divider, result text y-position, anti-aliasing, and font rasterization still require Android PNG capture.'
    )
}

$result | ConvertTo-Json -Depth 8
