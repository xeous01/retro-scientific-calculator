param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path,
    [string]$Serial = 'R5CT21P7QQA',
    # main 화면(basic/sci × portrait/landscape) 캡처 전에 "9"를 이만큼 눌러 천 단위 콤마가 들어간
    # 대표 결과(9 → 9, 9*9 → 999,999,999)를 띄운다. DSEG 콤마 폴백 줄-메트릭 수정(콤마가 있어도
    # 결과가 아래로 꺼지거나 잘리지 않음)을 baseline 시각 기준에 명시적으로 박기 위함. 0이면 기존처럼 "0".
    [int]$SampleNineCount = 9
)

$ErrorActionPreference = 'Stop'

$Package = 'com.seongji.retroscicalc'
$Activity = 'crc641f84ad03e3d4c730.MainActivity'
$BaselineDir = Join-Path $RepoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25'
$EvidenceDir = Join-Path $RepoRoot ('docs\quality\ui-evidence\{0}' -f (Get-Date -Format 'yyyy-MM-dd'))
$BackupDir = Join-Path $EvidenceDir ('galaxy-s22-baseline-before-refresh-{0}' -f (Get-Date -Format 'HHmmss'))

function Find-Adb {
    $roots = @($env:ANDROID_SDK_ROOT, $env:ANDROID_HOME, (Join-Path $env:LOCALAPPDATA 'Android\Sdk')) |
        Where-Object { $_ -and (Test-Path $_) }
    foreach ($root in $roots) {
        $candidate = Join-Path $root 'platform-tools\adb.exe'
        if (Test-Path $candidate) { return $candidate }
    }
    throw 'adb.exe not found'
}

$Adb = Find-Adb

function Invoke-Adb {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Args)
    & $Adb -s $Serial @Args
    if ($LASTEXITCODE -ne 0) {
        throw "adb failed: $($Args -join ' ')"
    }
}

function Set-Rotation([int]$Rotation) {
    Invoke-Adb @('shell', 'settings', 'put', 'system', 'accelerometer_rotation', '0') | Out-Null
    Invoke-Adb @('shell', 'settings', 'put', 'system', 'user_rotation', "$Rotation") | Out-Null
    Start-Sleep -Milliseconds 1400
}

function Tap([int]$X, [int]$Y, [int]$DelayMs = 900) {
    Invoke-Adb @('shell', 'input', 'tap', "$X", "$Y") | Out-Null
    Start-Sleep -Milliseconds $DelayMs
}

function Back([int]$DelayMs = 900) {
    Invoke-Adb @('shell', 'input', 'keyevent', 'BACK') | Out-Null
    Start-Sleep -Milliseconds $DelayMs
}

function Launch-App {
    Invoke-Adb @('shell', 'am', 'force-stop', $Package) | Out-Null
    Invoke-Adb @('shell', 'am', 'start', '-n', "$Package/$Activity") | Out-Null
    Start-Sleep -Milliseconds 3500
}

function Dump-Ui([string]$LocalPath) {
    $remote = '/sdcard/agent-baseline-window.xml'
    Invoke-Adb @('shell', 'uiautomator', 'dump', $remote) | Out-Null
    Invoke-Adb @('pull', $remote, $LocalPath) | Out-Null
    Invoke-Adb @('shell', 'rm', $remote) | Out-Null
}

function Capture([string]$PngName, [string]$XmlName = '') {
    $remote = '/sdcard/agent-baseline-capture.png'
    $pngPath = Join-Path $BaselineDir $PngName
    Write-Host "CAPTURE $PngName"
    Invoke-Adb @('shell', 'screencap', '-p', $remote) | Out-Null
    Invoke-Adb @('pull', $remote, $pngPath) | Out-Null
    Invoke-Adb @('shell', 'rm', $remote) | Out-Null
    if ($XmlName) {
        Dump-Ui (Join-Path $BaselineDir $XmlName)
    }
}

function Ensure-Basic([string]$Orientation) {
    $tmp = Join-Path $env:TEMP "agent-baseline-$Orientation.xml"
    Dump-Ui $tmp
    $xml = Get-Content -Raw $tmp
    # SCI 토글 좌표는 레이아웃 의존(외곽 패딩/LCD 높이 변경 시 이동). 현재 디자인(외곽 패딩 0) 기준
    # 가로 Toolbar_Sci_BasicLandscape bounds [119,417][336,533] 중심 = (227,475). 세로는 (162,770).
    if ($xml -match 'SCI\+') {
        if ($Orientation -eq 'portrait') { Tap 162 770 900 } else { Tap 227 475 900 }
    }
}

function Enter-SampleNumber([string]$Orientation) {
    # 결과 라벨에 콤마가 들어간 대표 숫자(999,999,999)를 띄운다. 좌표는 현재 잠긴 baseline XML
    # (_ui_main_basic_*.xml)에서 읽은 실기기 Key_9 / Key_Clear 버튼 중심이다(레이아웃 변경 시 갱신).
    if ($SampleNineCount -le 0) { return }
    if ($Orientation -eq 'portrait') { $clearX = 168; $clearY = 1332; $nineX = 666; $nineY = 1514 }
    else { $clearX = 1983; $clearY = 602; $nineX = 964; $nineY = 602 }
    Tap $clearX $clearY 600                                  # AC: 직전 값 제거(누적 입력 방지)
    for ($i = 0; $i -lt $SampleNineCount; $i++) { Tap $nineX $nineY 250 }
    Start-Sleep -Milliseconds 500
}

if (-not (Test-Path $BaselineDir)) {
    throw "Baseline directory not found: $BaselineDir"
}

New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null
Get-ChildItem $BaselineDir -File | Where-Object { $_.Extension -in '.png', '.xml' } | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $BackupDir $_.Name) -Force
}

$origAuto = (& $Adb -s $Serial shell settings get system accelerometer_rotation).Trim()
$origUser = (& $Adb -s $Serial shell settings get system user_rotation).Trim()

try {
    Launch-App

    Set-Rotation 0
    Ensure-Basic 'portrait'
    Enter-SampleNumber 'portrait'
    Capture 'main-basic-portrait.png' '_ui_main_basic_portrait.xml'
    Copy-Item (Join-Path $BaselineDir '_ui_main_basic_portrait.xml') (Join-Path $BaselineDir '_ui_main_portrait.xml') -Force
    Tap 162 770
    Capture 'main-sci-portrait.png' '_ui_main_sci_portrait.xml'
    Tap 162 770
    Tap 542 770
    Capture 'history-portrait.png'
    Back
    Tap 921 770
    Capture 'settings-portrait.png' '_ui_settings_portrait.xml'

    Tap 230 944
    Capture 'units-portrait.png'
    Back
    Tap 541 944
    Capture 'currency-portrait.png'
    Back
    Tap 852 944
    Capture 'statistics-portrait.png'
    Back
    Tap 230 1050 1300
    Capture 'graph-portrait.png'
    Back
    Tap 542 1050
    Capture 'programmer-portrait.png'
    Back
    Back

    Set-Rotation 1
    Ensure-Basic 'landscape'
    Enter-SampleNumber 'landscape'
    Capture 'main-basic-landscape.png' '_ui_main_basic_landscape.xml'
    Tap 227 475
    Capture 'main-sci-landscape.png' '_ui_main_sci_landscape.xml'
    Tap 227 475
    # 현재 가로 basic toolbar bounds:
    # HIST [573,417][789,533] 중심 (681,475), SET [1026,417][1242,533] 중심 (1134,475).
    # 기존 y=538은 버튼 본체 아래 shadow/틈으로 떨어져 앱 밖 화면을 캡처할 수 있었다.
    Tap 681 475
    Capture 'history-landscape.png'
    Back
    Tap 1134 475
    Capture 'settings-landscape.png' '_ui_settings_landscape.xml'

    Tap 1335 310
    Capture 'units-landscape.png'
    Back
    Tap 1648 310
    Capture 'currency-landscape.png'
    Back
    Tap 1960 310
    Capture 'statistics-landscape.png'
    Back
    Tap 1335 416 1300
    Capture 'graph-landscape.png'
    Back
    Tap 1648 416
    Capture 'programmer-landscape.png'
    Back
    Back
}
finally {
    if ($origAuto -match '^\d+$') { & $Adb -s $Serial shell settings put system accelerometer_rotation $origAuto | Out-Null }
    if ($origUser -match '^\d+$') { & $Adb -s $Serial shell settings put system user_rotation $origUser | Out-Null }
}

[pscustomobject]@{
    baselineDir = $BaselineDir
    backupDir = $BackupDir
    pngCount = @(Get-ChildItem $BaselineDir -File -Filter '*.png').Count
    xmlCount = @(Get-ChildItem $BaselineDir -File -Filter '*.xml').Count
} | ConvertTo-Json -Depth 3
