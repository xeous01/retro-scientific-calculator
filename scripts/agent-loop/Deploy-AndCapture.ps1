#requires -Version 5.1
<#
Single entry point used by Claude Code and Codex for build / install / launch /
capture against the Android emulator and/or Galaxy device.

See docs/agents/emulator-loop.md for the full contract. Do not bypass this
script by calling dotnet publish / adb / aapt directly.
#>

[CmdletBinding()]
param(
    [ValidateSet('doctor','build','install','launch','run','stop','uninstall','packages','nav3','orientation','tap','capture','all')]
    [string]$Action = 'all',

    [ValidateSet('auto','emulator','galaxy','both')]
    [string]$Target = 'auto',

    [ValidateSet('auto','Debug','Release')]
    [string]$Configuration = 'auto',

    [string]$Label,
    [int]$TapX = -1,
    [int]$TapY = -1,
    [string]$PackageId,
    [switch]$Both,
    [switch]$SkipBuild,
    [string]$DeviceSerial,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# --- Constants -------------------------------------------------------------

$RepoRoot      = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Csproj        = Join-Path $RepoRoot 'src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj'
$Package       = 'com.seongji.retroscicalc'
$Activity      = 'com.seongji.retroscicalc/crc641f84ad03e3d4c730.MainActivity'
$AdbPath       = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
$StateDir      = Join-Path $RepoRoot '.agent-loop'
$LastRunPath   = Join-Path $StateDir 'last-run.json'
$EvidenceRoot  = Join-Path $RepoRoot 'docs\quality\ui-evidence'

$ApkRelArm64   = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\android-arm64\com.seongji.retroscicalc-Signed.apk'
$ApkRelUniversal = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\com.seongji.retroscicalc-Signed.apk'
$ApkDebugMulti = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\com.seongji.retroscicalc-Signed.apk'

# --- Helpers ---------------------------------------------------------------

function Write-Step([string]$msg) { Write-Host "==> $msg" -ForegroundColor Cyan }
function Write-Info([string]$msg) { Write-Host "    $msg" -ForegroundColor DarkGray }
function Write-Ok  ([string]$msg) { Write-Host "    $msg" -ForegroundColor Green }
function Write-Warn2([string]$msg) { Write-Host "    $msg" -ForegroundColor Yellow }

function Assert-Adb {
    if (-not (Test-Path $AdbPath)) {
        Write-Error "adb not found at $AdbPath. Install Android SDK platform-tools."
        exit 2
    }
}

function Get-Devices {
    Assert-Adb
    $raw = & $AdbPath devices 2>$null | Select-Object -Skip 1
    $list = @()
    foreach ($line in $raw) {
        if ($line -match '^\s*([^\s]+)\s+device\s*$') {
            $serial = $Matches[1]
            $kind = if ($serial -like 'emulator-*') { 'emulator' } else { 'galaxy' }
            $list += [pscustomobject]@{ Serial = $serial; Kind = $kind }
        }
    }
    return ,$list
}

function Resolve-ConfigForKind([string]$kind) {
    if ($Configuration -ne 'auto') { return $Configuration }
    if ($Action -eq 'run') { return 'Debug' }
    if ($kind -eq 'galaxy') { return 'Release' } else { return 'Debug' }
}

function Resolve-ApkForKind([string]$kind) {
    $cfg = Resolve-ConfigForKind $kind
    if ($kind -eq 'galaxy') { return (Join-Path $RepoRoot $ApkRelArm64) }
    if ($cfg -eq 'Release') { return (Join-Path $RepoRoot $ApkRelUniversal) }
    return (Join-Path $RepoRoot $ApkDebugMulti)
}

function Plan-Targets([string]$action, [object[]]$devices) {
    $emul = @($devices | Where-Object { ($_.Kind) -eq 'emulator' })
    $gal  = @($devices | Where-Object { ($_.Kind) -eq 'galaxy' })

    if ($DeviceSerial) {
        $hit = $devices | Where-Object { ($_.Serial) -eq $DeviceSerial }
        if (-not $hit) { Write-Error "DeviceSerial $DeviceSerial not in adb devices."; exit 2 }
        return ,@($hit)
    }

    switch ($Target) {
        'emulator' {
            if ($emul.Count -eq 0) { Write-Error 'No emulator connected (-Target emulator).'; exit 2 }
            if ($emul.Count -gt 1) { Write-Error "Multiple emulators connected; pass -DeviceSerial."; exit 2 }
            return ,@($emul[0])
        }
        'galaxy' {
            if ($gal.Count -eq 0) { Write-Error 'No Galaxy (physical) device (-Target galaxy).'; exit 2 }
            if ($gal.Count -gt 1) { Write-Error "Multiple physical devices; pass -DeviceSerial."; exit 2 }
            return ,@($gal[0])
        }
        'both' {
            if ($emul.Count -eq 0 -or $gal.Count -eq 0) {
                Write-Error '-Target both requires one emulator AND one Galaxy connected.'; exit 2
            }
            return ,@($gal[0], $emul[0])
        }
        default {
            # auto routing per action
            if ($devices.Count -eq 0) { Write-Error 'No devices connected. Start the emulator or plug in the Galaxy.'; exit 2 }
            switch ($action) {
                'capture' {
                    if ($emul.Count -ge 1) { return ,@($emul[0]) }
                    if ($gal.Count -ge 1)  { Write-Warn2 'No emulator; capturing on Galaxy. Rotation flags will be ignored.'; return ,@($gal[0]) }
                    Write-Error 'No devices connected.'; exit 2
                }
                'run' {
                    if ($emul.Count -ge 1) { return ,@($emul[0]) }
                    Write-Error 'Fast run requires an emulator target.'; exit 2
                }
                default {
                    # build / install / launch / all: galaxy first, both if both present
                    $picks = @()
                    if ($gal.Count -ge 1)  { $picks += $gal[0] }
                    if ($emul.Count -ge 1) { $picks += $emul[0] }
                    if ($gal.Count -gt 1 -or $emul.Count -gt 1) {
                        Write-Warn2 'Multiple devices of same kind; using first of each. Pass -DeviceSerial to override.'
                    }
                    return ,$picks
                }
            }
        }
    }
}

function Invoke-Build([string]$kind) {
    $cfg = Resolve-ConfigForKind $kind
    $verb = if ($Action -eq 'run') { 'build' } else { 'publish' }
    $args = @($verb, $Csproj, '-f', 'net9.0-android', '-c', $cfg, '--nologo')
    if ($kind -eq 'galaxy') {
        $args += @('-p:RuntimeIdentifier=android-arm64', '-p:AndroidPackageFormat=apk')
    }
    elseif ($Action -eq 'run' -and $cfg -eq 'Debug') {
        $args += @('-p:EmbedAssembliesIntoApk=true', '-p:AndroidPackageFormat=apk')
    }
    Write-Step "Build [$kind / $cfg]"
    Write-Info ("dotnet " + ($args -join ' '))
    if ($DryRun) { return 0 }
    & dotnet @args | Out-Host
    return $LASTEXITCODE
}

function Invoke-Install([string]$serial, [string]$kind) {
    $apk = Resolve-ApkForKind $kind
    if (-not (Test-Path $apk)) {
        Write-Error "APK missing for $kind at $apk. Run -Action build first."
        return 4
    }
    Write-Step "Install [$kind $serial]"
    Write-Info "apk: $apk"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial install -r $apk | Out-Host
    return $LASTEXITCODE
}

function Invoke-Launch([string]$serial, [string]$kind) {
    Write-Step "Launch [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell am force-stop --user 0 $Package | Out-Null
    & $AdbPath -s $serial shell am start -W -n $Activity | Out-Host
    return $LASTEXITCODE
}

function Invoke-Stop([string]$serial, [string]$kind) {
    Write-Step "Stop app [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell am force-stop --user 0 $Package | Out-Null
    return $LASTEXITCODE
}

function Invoke-Uninstall([string]$serial, [string]$kind) {
    $targetPackage = if ($PackageId) { $PackageId } else { $Package }
    Write-Step "Uninstall app [$kind $serial]"
    Write-Info "package: $targetPackage"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial uninstall $targetPackage | Out-Host
    return $LASTEXITCODE
}

function Invoke-Packages([string]$serial, [string]$kind) {
    Write-Step "Packages [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell pm list packages -3 | Out-Host
    return $LASTEXITCODE
}

function Invoke-ThreeButtonNavigation([string]$serial, [string]$kind) {
    if ($kind -ne 'emulator') {
        Write-Error 'nav3 is only allowed on emulator targets. Do not change navigation mode on a physical Galaxy.'
        return 4
    }
    Write-Step "Enable 3-button navigation [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.threebutton | Out-Host
    $exit = $LASTEXITCODE
    & $AdbPath -s $serial shell settings put secure navigation_mode 0 | Out-Null
    & $AdbPath -s $serial shell cmd statusbar collapse | Out-Null
    return $exit
}

function Invoke-EmulatorOrientationUnlocked([string]$serial, [string]$kind) {
    if ($kind -ne 'emulator') {
        Write-Error 'orientation is only allowed on emulator targets. Do not change rotation mode on a physical Galaxy.'
        return 4
    }
    Write-Step "Unlock emulator orientation [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
    $exit = $LASTEXITCODE
    & $AdbPath -s $serial shell settings put system accelerometer_rotation 1 | Out-Null
    & $AdbPath -s $serial shell cmd statusbar collapse | Out-Null
    Start-Sleep -Milliseconds 400
    return $exit
}

function Invoke-Tap([string]$serial, [string]$kind) {
    if ($TapX -lt 0 -or $TapY -lt 0) {
        Write-Error '-TapX and -TapY are required for -Action tap.'
        return 5
    }
    Write-Step "Tap [$kind $serial]"
    Write-Info "x=$TapX y=$TapY"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial shell input tap $TapX $TapY | Out-Null
    return $LASTEXITCODE
}

function Ensure-EmulatorMouseControls([string]$serial, [string]$kind) {
    if ($kind -ne 'emulator') { return 0 }
    $navExit = Invoke-ThreeButtonNavigation $serial $kind
    if ($navExit -ne 0) { return $navExit }
    return Invoke-EmulatorOrientationUnlocked $serial $kind
}

function Get-CurrentOrientation([string]$serial) {
    $out = & $AdbPath -s $serial shell dumpsys input 2>$null | Select-String -Pattern 'SurfaceOrientation: (\d+)' | Select-Object -First 1
    if ($out -and $out.Matches.Count -gt 0) {
        $o = [int]$out.Matches[0].Groups[1].Value
        if ($o -eq 1 -or $o -eq 3) { return 'landscape' }
        return 'portrait'
    }
    return 'current'
}

function Save-Capture([string]$serial, [string]$kind, [string]$orientation) {
    $date = Get-Date -Format 'yyyy-MM-dd'
    $hm   = Get-Date -Format 'HHmmss'
    $dir  = Join-Path $EvidenceRoot $date
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $localPath = Join-Path $dir ("{0}-{1}-{2}.png" -f $Label, $hm, $orientation)
    $remote    = "/sdcard/agent-loop-capture.png"
    Write-Info "[$kind $serial] -> $localPath"
    if ($DryRun) { return $localPath }
    & $AdbPath -s $serial shell screencap -p $remote | Out-Null
    & $AdbPath -s $serial pull $remote $localPath | Out-Null
    & $AdbPath -s $serial shell rm $remote | Out-Null
    if (-not (Test-Path $localPath)) {
        Write-Error "Capture failed: $localPath not produced."
        return $null
    }
    return $localPath
}

function Invoke-Capture([string]$serial, [string]$kind) {
    if (-not $Label) { Write-Error '-Label <kebab-case> is required for capture.'; exit 5 }
    if ($Label -notmatch '^[a-z0-9]+(-[a-z0-9]+)*$') { Write-Error "-Label must be kebab-case (lower, digits, '-')."; exit 5 }

    $captures = @()

    if ($Both -and $kind -eq 'galaxy') {
        Write-Warn2 'Ignoring -Both on Galaxy (user controls physical rotation).'
        $captures += (Save-Capture $serial $kind (Get-CurrentOrientation $serial))
    }
    elseif ($Both) {
        # emulator: lock rotation, capture both, restore
        $origAuto = (& $AdbPath -s $serial shell settings get system accelerometer_rotation).Trim()
        $origUser = (& $AdbPath -s $serial shell settings get system user_rotation).Trim()
        try {
            & $AdbPath -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
            & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
            Start-Sleep -Milliseconds 600
            $captures += (Save-Capture $serial $kind 'portrait')
            & $AdbPath -s $serial shell settings put system user_rotation 1 | Out-Null
            Start-Sleep -Milliseconds 600
            $captures += (Save-Capture $serial $kind 'landscape')
        }
        finally {
            & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
            & $AdbPath -s $serial shell settings put system accelerometer_rotation 1 | Out-Null
        }
    }
    else {
        $captures += (Save-Capture $serial $kind (Get-CurrentOrientation $serial))
    }

    return $captures
}

function Invoke-Doctor {
    Write-Step 'Doctor'
    Write-Info "adb:    $AdbPath  exists=$(Test-Path $AdbPath)"
    Write-Info "dotnet: $((Get-Command dotnet -ErrorAction SilentlyContinue).Source)"
    $aapt = Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Android\Sdk\build-tools') -Filter aapt.exe -Recurse -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
    Write-Info "aapt:   $($aapt.FullName)"
    Write-Info "csproj: $Csproj  exists=$(Test-Path $Csproj)"
    Write-Host ''
    Write-Step 'adb devices (raw)'
    & $AdbPath devices | Out-Host
    Write-Host ''
    $devs = Get-Devices
    Write-Step "Classified ($($devs.Count))"
    foreach ($d in $devs) {
        $boot = (& $AdbPath -s $d.Serial shell getprop init.svc.bootanim 2>$null).Trim()
        $lock = (& $AdbPath -s $d.Serial shell dumpsys window 2>$null | Select-String 'mDreamingLockscreen' | Select-Object -First 1)
        Write-Info ("{0,-18} {1,-8} bootanim={2} lock={3}" -f $d.Serial, $d.Kind, $boot, ($lock -as [string]))
    }
    return 0
}

function Save-LastRun([string]$action, [object[]]$results, [object]$captures) {
    if (-not (Test-Path $StateDir)) { New-Item -ItemType Directory -Force -Path $StateDir | Out-Null }
    $payload = [ordered]@{
        timestamp   = (Get-Date).ToString('o')
        action      = $action
        target      = $Target
        configuration = $Configuration
        results     = $results
        lastCapture = $captures
    }
    $payload | ConvertTo-Json -Depth 6 | Set-Content -Path $LastRunPath -Encoding UTF8
    Write-Info "state -> $LastRunPath"
}

# --- Main ------------------------------------------------------------------

if ($Action -eq 'doctor') { exit (Invoke-Doctor) }

$devices = Get-Devices
$picks = Plan-Targets $Action $devices

$results = @()
$worstExit = 0
$captures = $null

foreach ($p in $picks) {
    $kind   = $p.Kind
    $serial = $p.Serial
    $cfg    = Resolve-ConfigForKind $kind
    $apk    = Resolve-ApkForKind $kind
    $row = [ordered]@{
        target        = $kind
        serial        = $serial
        configuration = $cfg
        apk           = (Resolve-Path -Path $apk -ErrorAction SilentlyContinue | ForEach-Object Path) -as [string]
        buildExit     = $null
        installExit   = $null
        launchExit    = $null
        stopExit      = $null
        uninstallExit = $null
        packagesExit  = $null
        nav3Exit      = $null
        orientationExit = $null
        tapExit       = $null
        captureExit   = $null
    }

    if ($Action -eq 'run' -and $kind -ne 'emulator') {
        Write-Error 'Fast run is emulator-only. Use -Action install -Target galaxy -Configuration Release for phones.'
        if (2 -gt $worstExit) { $worstExit = 2 }
        $results += [pscustomobject]$row
        continue
    }

    if ($Action -in 'build','install','launch','run','all') {
        if ($kind -eq 'emulator' -and $Action -in 'install','launch','run','all') {
            $row.nav3Exit = Ensure-EmulatorMouseControls $serial $kind
            if ($row.nav3Exit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 }; $results += [pscustomobject]$row; continue }
        }
        if ($Action -in 'build','install','run','all') {
            if ($SkipBuild) {
                Write-Step "Build skipped [$kind / $cfg]"
                Write-Info "using existing apk: $apk"
                if (-not (Test-Path $apk)) {
                    Write-Error "APK missing for $kind at $apk. Run without -SkipBuild first."
                    if (3 -gt $worstExit) { $worstExit = 3 }
                    $results += [pscustomobject]$row
                    continue
                }
                $row.buildExit = 0
            }
            else {
                $row.buildExit = Invoke-Build $kind
                if ($row.buildExit -ne 0) { if (3 -gt $worstExit) { $worstExit = 3 }; $results += [pscustomobject]$row; continue }
            }
            $row.apk = (Resolve-Path -Path $apk -ErrorAction SilentlyContinue | ForEach-Object Path) -as [string]
        }
        if ($Action -in 'install','run','all') {
            $row.installExit = Invoke-Install $serial $kind
            if ($row.installExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 }; $results += [pscustomobject]$row; continue }
        }
        if ($Action -in 'launch','run','all') {
            $row.launchExit = Invoke-Launch $serial $kind
            if ($row.launchExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
        }
    }
    elseif ($Action -eq 'stop') {
        $row.stopExit = Invoke-Stop $serial $kind
        if ($row.stopExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'uninstall') {
        $row.uninstallExit = Invoke-Uninstall $serial $kind
        if ($row.uninstallExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'packages') {
        $row.packagesExit = Invoke-Packages $serial $kind
        if ($row.packagesExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'nav3') {
        $row.nav3Exit = Invoke-ThreeButtonNavigation $serial $kind
        if ($row.nav3Exit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'orientation') {
        $row.orientationExit = Invoke-EmulatorOrientationUnlocked $serial $kind
        if ($row.orientationExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'tap') {
        $row.tapExit = Invoke-Tap $serial $kind
        if ($row.tapExit -ne 0) { if (5 -gt $worstExit) { $worstExit = 5 } }
    }
    elseif ($Action -eq 'capture') {
        $caps = Invoke-Capture $serial $kind
        $row.captureExit = if ($caps -and @($caps | Where-Object { $_ }).Count -gt 0) { 0 } else { 5 }
        if ($row.captureExit -ne 0 -and 5 -gt $worstExit) { $worstExit = 5 }
        $captures = $caps
    }

    $results += [pscustomobject]$row
}

Save-LastRun $Action $results $captures

Write-Host ''
Write-Step 'Summary'
foreach ($r in $results) {
    Write-Host ("    {0,-9} {1,-18} cfg={2,-7} build={3} install={4} launch={5} stop={6} uninstall={7} packages={8} nav3={9} orientation={10} tap={11} capture={12}" -f `
        $r.target, $r.serial, $r.configuration, $r.buildExit, $r.installExit, $r.launchExit, $r.stopExit, $r.uninstallExit, $r.packagesExit, $r.nav3Exit, $r.orientationExit, $r.tapExit, $r.captureExit)
    if ($r.apk) { Write-Host "      apk: $($r.apk)" -ForegroundColor DarkGray }
}
if ($captures) {
    Write-Host '    captures:' -ForegroundColor DarkGray
    foreach ($c in $captures) { if ($c) { Write-Host "      $c" -ForegroundColor DarkGray } }
}

exit $worstExit
