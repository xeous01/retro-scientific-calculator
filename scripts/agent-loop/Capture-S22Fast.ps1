#requires -Version 5.1
<#
Development-only S22 Ultra warm capture loop.

This wrapper keeps the S22 matrix AVD alive between same-slug runs so repeated
layout checks avoid cold boot cost. Use the normal Capture-AndroidDeviceMatrix
cold run for final evidence.
#>

[CmdletBinding()]
param(
    [string]$Apk,
    [string]$SeedDisplayValue = '999999999',
    [switch]$Headed,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$MatrixScript = Join-Path $PSScriptRoot 'Capture-AndroidDeviceMatrix.ps1'

if (-not (Test-Path $MatrixScript)) {
    throw "Capture-AndroidDeviceMatrix.ps1 missing at $MatrixScript"
}

if (-not $Apk) {
    $Apk = Join-Path $RepoRoot 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.silverbell.retroscicalc-Signed.apk'
}

if (-not (Test-Path $Apk)) {
    throw "APK not found at $Apk. Build Debug x64 first, then rerun Capture-S22Fast.ps1."
}

Write-Host 'S22 fast capture: development warm evidence, not final cold evidence.' -ForegroundColor Cyan
Write-Host 'FastMatrix will reuse a running DeviceMatrix_galaxy_s22_ultra_user AVD when available and keep it alive after success.' -ForegroundColor DarkGray

$args = @(
    '-NoProfile',
    '-File', $MatrixScript,
    '-Slugs', 'galaxy_s22_ultra_user',
    '-FastMatrix',
    '-SeedDisplayValue', $SeedDisplayValue,
    '-Apk', $Apk
)

if ($Headed) { $args += '-Headed' }
if ($DryRun) { $args += '-DryRun' }

& pwsh @args
exit $LASTEXITCODE
