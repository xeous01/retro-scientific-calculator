<#
.SYNOPSIS
    두 PNG가 픽셀 단위로 동일한지 검사한다.

.DESCRIPTION
    에이전트가 "동일/픽셀 동일/no-op"라고 주장하기 전에 반드시 이 스크립트로
    숫자 결과를 받아야 한다 (docs/agents/emulator-loop.md 9.6절 룰).

    1) SHA-256이 같으면 byte-identical → Equal=$true, Method=sha256.
    2) 다르면 System.Drawing으로 32bpp ARGB 픽셀 비교 → 다른 픽셀 수와 비율 반환.
    3) 해상도가 다르면 Equal=$false, Method=dim.

    JSON 한 줄을 stdout에 출력해 결과를 그대로 사용자에게 보여줄 수 있다.

.PARAMETER Left
    비교 대상 1 (절대 또는 상대 경로).

.PARAMETER Right
    비교 대상 2.

.PARAMETER Tolerance
    Equal=$true로 보고하기 위한 최대 픽셀 차이 비율 (0 = 완전 동일 요구).
    기본 0. 갤럭시 상태바 시계처럼 환경 차이가 큰 경우에만 0보다 큰 값을 명시.

.EXAMPLE
    pwsh -NoProfile -File .\scripts\agent-loop\Compare-PngPair.ps1 `
        -Left "docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\main-basic-portrait.png" `
        -Right "docs\quality\ui-evidence\2026-05-25\phone-21-current-155209-current.png"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Left,
    [Parameter(Mandatory)][string]$Right,
    [double]$Tolerance = 0.0
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $Left))  { throw "Left not found: $Left" }
if (-not (Test-Path -LiteralPath $Right)) { throw "Right not found: $Right" }

$leftAbs  = (Resolve-Path -LiteralPath $Left).Path
$rightAbs = (Resolve-Path -LiteralPath $Right).Path

$h1 = (Get-FileHash -Algorithm SHA256 -LiteralPath $leftAbs).Hash
$h2 = (Get-FileHash -Algorithm SHA256 -LiteralPath $rightAbs).Hash

if ($h1 -eq $h2) {
    $result = [ordered]@{
        equal          = $true
        method         = 'sha256'
        sha256         = $h1
        diffPixels     = 0
        totalPixels    = 0
        diffPercent    = 0
        tolerance      = $Tolerance
        left           = $leftAbs
        right          = $rightAbs
    }
    $result | ConvertTo-Json -Compress
    exit 0
}

Add-Type -AssemblyName System.Drawing
$b1 = [System.Drawing.Bitmap]::FromFile($leftAbs)
$b2 = [System.Drawing.Bitmap]::FromFile($rightAbs)

try {
    if ($b1.Width -ne $b2.Width -or $b1.Height -ne $b2.Height) {
        $result = [ordered]@{
            equal       = $false
            method      = 'dim'
            leftSize    = "$($b1.Width)x$($b1.Height)"
            rightSize   = "$($b2.Width)x$($b2.Height)"
            tolerance   = $Tolerance
            left        = $leftAbs
            right       = $rightAbs
        }
        $result | ConvertTo-Json -Compress
        exit 2
    }

    $rect   = [System.Drawing.Rectangle]::new(0, 0, $b1.Width, $b1.Height)
    $fmt    = [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
    $mode   = [System.Drawing.Imaging.ImageLockMode]::ReadOnly
    $d1     = $b1.LockBits($rect, $mode, $fmt)
    $d2     = $b2.LockBits($rect, $mode, $fmt)
    $bytes  = $d1.Stride * $d1.Height
    $a1     = New-Object byte[] $bytes
    $a2     = New-Object byte[] $bytes
    [System.Runtime.InteropServices.Marshal]::Copy($d1.Scan0, $a1, 0, $bytes)
    [System.Runtime.InteropServices.Marshal]::Copy($d2.Scan0, $a2, 0, $bytes)
    $b1.UnlockBits($d1); $b2.UnlockBits($d2)

    $diff  = 0
    for ($i = 0; $i -lt $bytes; $i += 4) {
        if ($a1[$i]     -ne $a2[$i]     -or
            $a1[$i + 1] -ne $a2[$i + 1] -or
            $a1[$i + 2] -ne $a2[$i + 2] -or
            $a1[$i + 3] -ne $a2[$i + 3]) {
            $diff++
        }
    }

    $total = [int64]$b1.Width * [int64]$b1.Height
    $pct   = if ($total -gt 0) { [math]::Round(100.0 * $diff / $total, 6) } else { 0 }
    $equal = ($pct -le ($Tolerance * 100.0))

    $result = [ordered]@{
        equal       = $equal
        method      = 'pixel'
        diffPixels  = $diff
        totalPixels = $total
        diffPercent = $pct
        tolerance   = $Tolerance
        left        = $leftAbs
        right       = $rightAbs
    }
    $result | ConvertTo-Json -Compress
    if ($equal) { exit 0 } else { exit 1 }
}
finally {
    $b1.Dispose(); $b2.Dispose()
}
