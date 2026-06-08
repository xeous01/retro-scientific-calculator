#requires -Version 5.1
<#
Tier 0 layout-spec gate.

This runs only net9.0 unit tests. It does not boot Android, render Skia pixels,
or replace Tier 1/2 screenshot evidence.
#>

[CmdletBinding()]
param(
    [switch]$UpdateSnapshot
)

$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$testProject = Join-Path $repoRoot 'tests\ScientificCalculator.Mobile.Tests\ScientificCalculator.Mobile.Tests.csproj'

if ($UpdateSnapshot) {
    $env:UPDATE_BASELINE_SNAPSHOT = '1'
} else {
    Remove-Item Env:UPDATE_BASELINE_SNAPSHOT -ErrorAction SilentlyContinue
}

Write-Host 'Tier 0 LayoutSpec 검증을 실행합니다. Android 픽셀 캡처를 대체하지 않습니다.' -ForegroundColor Cyan
dotnet test $testProject -f net9.0 --filter LayoutSpec --no-restore
exit $LASTEXITCODE
