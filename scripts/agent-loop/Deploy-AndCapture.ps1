#requires -Version 5.1
<#
Single entry point used by Claude Code and Codex for build / install / launch /
capture against the Android emulator and/or Galaxy device.

See docs/agents/emulator-loop.md for the full contract. Do not bypass this
script by calling dotnet publish / adb / aapt directly.
#>

[CmdletBinding()]
param(
    [ValidateSet('doctor','build','install','launch','run','stop','uninstall','packages','nav3','orientation','tap','capture','device-state','logcat','all')]
    [string]$Action = 'all',

    [ValidateSet('auto','emulator','galaxy','both')]
    [string]$Target = 'auto',

    [ValidateSet('auto','Debug','Release')]
    [string]$Configuration = 'auto',

    [ValidateSet('Free','Pro')]
    [string]$Edition = 'Free',

    [string]$Label,
    [int]$TapX = -1,
    [int]$TapY = -1,
    [string]$PackageId,
    [string]$DeviceState,
    [int]$LogcatLines = 400,
    [switch]$Both,
    [switch]$WarmLaunch,
    [switch]$SkipBuild,
    [switch]$BuildPerformanceSummary,
    [ValidateSet('Embedded','FastDeployment')]
    [string]$DebugDeployMode = 'Embedded',
    [string]$DeviceSerial,
    [string]$AvdName = 'CalcPreview_Pixel6Pro',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# --- Constants -------------------------------------------------------------

$RepoRoot      = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Csproj        = Join-Path $RepoRoot 'src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj'
$Package       = if ($Edition -eq 'Pro') { 'com.silverbell.retroscicalc.pro' } else { 'com.silverbell.retroscicalc' }
$Activity      = "$Package/crc641f84ad03e3d4c730.MainActivity"
$AdbPath       = Join-Path $env:LOCALAPPDATA 'Android\Sdk\platform-tools\adb.exe'
$StateDir      = Join-Path $RepoRoot '.agent-loop'
$LastRunPath   = Join-Path $StateDir 'last-run.json'
$EvidenceRoot  = Join-Path $RepoRoot 'docs\quality\ui-evidence'

$ApkRelArm64   = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\android-arm64\com.silverbell.retroscicalc-Signed.apk'
$ApkRelUniversal = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\com.silverbell.retroscicalc-Signed.apk'
$ApkDebugArm64 = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-arm64\com.silverbell.retroscicalc-Signed.apk'
$ApkDebugMulti = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\com.silverbell.retroscicalc-Signed.apk'
$ApkDebugX64   = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.silverbell.retroscicalc-Signed.apk'
$ApkProRelArm64 = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\android-arm64\com.silverbell.retroscicalc.pro-Signed.apk'
$ApkProRelUniversal = 'src\ScientificCalculator.Mobile\bin\Release\net9.0-android\com.silverbell.retroscicalc.pro-Signed.apk'
$ApkProDebugArm64 = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-arm64\com.silverbell.retroscicalc.pro-Signed.apk'
$ApkProDebugMulti = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\com.silverbell.retroscicalc.pro-Signed.apk'
$ApkProDebugX64 = 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.silverbell.retroscicalc.pro-Signed.apk'

# --- Helpers ---------------------------------------------------------------

function Write-Step([string]$msg) { Write-Host "==> $msg" -ForegroundColor Cyan }
function Write-Info([string]$msg) { Write-Host "    $msg" -ForegroundColor DarkGray }
function Write-Ok  ([string]$msg) { Write-Host "    $msg" -ForegroundColor Green }
function Write-Warn2([string]$msg) { Write-Host "    $msg" -ForegroundColor Yellow }

$script:LastStepSeconds = $null
$script:LastAndroidTotalTimeMs = $null
$script:LastAndroidWaitTimeMs = $null
$script:LastFastDeployCacheHit = $null
$script:LastEmulatorBootSeconds = $null
$script:LastEmulatorReused = $null

function Invoke-TimedProcess([scriptblock]$Command) {
    $script:LastStepSeconds = $null
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        & $Command | Out-Host
        return $LASTEXITCODE
    }
    finally {
        $sw.Stop()
        $script:LastStepSeconds = [math]::Round($sw.Elapsed.TotalSeconds, 1)
        Write-Info ("elapsed: {0:n1}s" -f $sw.Elapsed.TotalSeconds)
    }
}

function Format-StepSeconds([object]$value) {
    if ($null -eq $value) { return '-' }
    return ("{0}s" -f $value)
}

function New-FileSha256([string]$path) {
    return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
}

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
    return 'Debug'
}

function Resolve-ApkForKind([string]$kind) {
    $cfg = Resolve-ConfigForKind $kind
    if ($Edition -eq 'Pro') {
        if ($kind -eq 'galaxy') {
            if ($cfg -eq 'Release') { return (Join-Path $RepoRoot $ApkProRelArm64) }
            return (Join-Path $RepoRoot $ApkProDebugArm64)
        }
        if ($cfg -eq 'Release') { return (Join-Path $RepoRoot $ApkProRelUniversal) }
        if ($kind -eq 'emulator') { return (Join-Path $RepoRoot $ApkProDebugX64) }
        return (Join-Path $RepoRoot $ApkProDebugMulti)
    }
    if ($kind -eq 'galaxy') {
        if ($cfg -eq 'Release') { return (Join-Path $RepoRoot $ApkRelArm64) }
        return (Join-Path $RepoRoot $ApkDebugArm64)
    }
    if ($cfg -eq 'Release') { return (Join-Path $RepoRoot $ApkRelUniversal) }
    if ($kind -eq 'emulator') { return (Join-Path $RepoRoot $ApkDebugX64) }
    return (Join-Path $RepoRoot $ApkDebugMulti)
}

function Get-EffectiveDeployMode([string]$kind) {
    $cfg = Resolve-ConfigForKind $kind
    if ($Action -eq 'run' -and $kind -eq 'emulator' -and $cfg -eq 'Debug') {
        return $DebugDeployMode
    }
    return 'Embedded'
}

function Assert-DebugDeployModeAllowed([string]$kind) {
    if ($DebugDeployMode -ne 'FastDeployment') { return 0 }

    $cfg = Resolve-ConfigForKind $kind
    if ($Action -eq 'run' -and $kind -eq 'emulator' -and $cfg -eq 'Debug') {
        return 0
    }

    Write-Error 'FastDeployment is only supported for -Action run -Target emulator with Debug configuration.'
    return 2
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

function Invoke-Build([string]$kind, [string]$deployMode) {
    $cfg = Resolve-ConfigForKind $kind
    $verb = if ($Action -eq 'run') { 'build' } else { 'publish' }
    $dotnetArgs = @(
        $verb, $Csproj,
        '-f', 'net9.0-android',
        '-c', $cfg,
        '--nologo',
        "-p:RetroSciCalcEdition=$Edition",
        '-p:UseSharedCompilation=false',
        '/nr:false'
    )
    if ($BuildPerformanceSummary) {
        $dotnetArgs += '-clp:PerformanceSummary'
    }
    if ($kind -eq 'galaxy' -and $cfg -eq 'Debug') {
        $dotnetArgs += @('-p:RuntimeIdentifier=android-arm64', '-p:EmbedAssembliesIntoApk=true', '-p:AndroidPackageFormat=apk')
    }
    elseif ($kind -eq 'galaxy') {
        $dotnetArgs += @('-p:RuntimeIdentifier=android-arm64', '-p:AndroidPackageFormat=apk')
    }
    elseif ($kind -eq 'emulator' -and $cfg -eq 'Debug' -and $deployMode -eq 'Embedded') {
        $dotnetArgs += @('-p:RuntimeIdentifier=android-x64', '-p:EmbedAssembliesIntoApk=true', '-p:AndroidPackageFormat=apk')
    }
    elseif ($Action -eq 'run' -and $cfg -eq 'Debug' -and $deployMode -eq 'FastDeployment') {
        $dotnetArgs += @('-p:RuntimeIdentifier=android-x64', '-p:AndroidPackageFormat=apk')
    }
    Write-Step "Build [$kind / $cfg]"
    Write-Info "deploy mode: $deployMode"
    Write-Info ("dotnet " + ($dotnetArgs -join ' '))
    if ($DryRun) { return 0 }
    return Invoke-TimedProcess { & dotnet @dotnetArgs }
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
    return Invoke-TimedProcess { & $AdbPath -s $serial install --no-incremental -r $apk }
}

function Test-PackageInstalled([string]$serial) {
    $result = & $AdbPath -s $serial shell pm list packages $Package 2>$null
    if ($null -eq $result) { return $false }
    $joined = ($result -join "`n").Trim()
    return ($joined -match ("(?m)^package:" + [regex]::Escape($Package) + '\s*$'))
}

function Get-EmulatorAvdName([string]$serial) {
    $out = & $AdbPath -s $serial emu avd name 2>$null
    if ($null -eq $out) { return $null }
    $lines = @($out)
    foreach ($line in $lines) {
        $text = ($line -as [string]).Trim()
        if (-not $text) { continue }
        if ($text -eq 'OK' -or $text -match '^OK$') { continue }
        return $text
    }
    return $null
}

function Stop-StaleMatrixEmulatorsForVisibleLoop {
    if ($DeviceSerial) { return }
    if ($Target -eq 'galaxy') { return }
    if ($Target -eq 'both') { return }
    $emulatorActions = @('install','launch','run','stop','uninstall','packages','nav3','orientation','tap','capture','device-state','logcat','all')
    if ($emulatorActions -notcontains $Action) { return }

    # Get-Devices는 ,$list로 감싸 반환하므로 0-device일 때 직접 파이프하면 StrictMode에서
    # 빈 배열에 $_.Kind 접근으로 throw한다. 변수에 먼저 받은 뒤 파이프하면 0/1/N 모두 안전하다.
    $allDevices = Get-Devices
    $emulators = @($allDevices | Where-Object { $_.Kind -eq 'emulator' })
    if ($emulators.Count -le 1) { return }

    $killed = 0
    foreach ($emu in $emulators) {
        $avdName = Get-EmulatorAvdName $emu.Serial
        if ($avdName -and $avdName -like 'DeviceMatrix_*') {
            Write-Warn2 "stale matrix emulator cleanup: killing $($emu.Serial) ($avdName)"
            try { & $AdbPath -s $emu.Serial emu kill 2>$null | Out-Null } catch {}
            $killed++
        }
    }

    if ($killed -eq 0) { return }

    $deadline = (Get-Date).AddSeconds(45)
    do {
        Start-Sleep -Seconds 3
        $allRemaining = Get-Devices
        $remaining = @($allRemaining | Where-Object { $_.Kind -eq 'emulator' })
    } while ($remaining.Count -gt 1 -and (Get-Date) -lt $deadline)

    $remainingSerials = @($remaining | ForEach-Object { $_.Serial })
    if ($remainingSerials.Count -gt 0) {
        Write-Info ("remaining emulator(s): " + ($remainingSerials -join ', '))
    }
}

function Find-EmulatorExe {
    $sdkRoots = @($env:ANDROID_SDK_ROOT, $env:ANDROID_HOME, (Join-Path $env:LOCALAPPDATA 'Android\Sdk')) | Where-Object { $_ }
    foreach ($root in $sdkRoots) {
        $candidate = Join-Path $root 'emulator\emulator.exe'
        if (Test-Path $candidate) { return $candidate }
    }

    return $null
}

function Start-VisibleEmulatorIfNeeded {
    if ($DeviceSerial) { return }
    if ($Target -ne 'emulator') { return }
    $emulatorActions = @('install','launch','run','stop','uninstall','packages','nav3','orientation','tap','capture','device-state','logcat','all')
    if ($emulatorActions -notcontains $Action) { return }

    $devices = Get-Devices
    $emulators = @($devices | Where-Object { $_.Kind -eq 'emulator' })
    if ($emulators.Count -ge 1) {
        $script:LastEmulatorReused = $true
        $script:LastEmulatorBootSeconds = 0
        return
    }

    $emuPath = Find-EmulatorExe
    if (-not $emuPath) {
        Write-Error 'emulator.exe not found in ANDROID_SDK_ROOT/ANDROID_HOME/LOCALAPPDATA.'
        exit 2
    }

    Write-Step "Start visible emulator [$AvdName]"
    Write-Info "emulator: $emuPath"
    if ($DryRun) {
        $script:LastEmulatorReused = $false
        $script:LastEmulatorBootSeconds = 0
        return
    }

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    Start-Process -FilePath $emuPath -ArgumentList @('-avd', $AvdName, '-netdelay', 'none', '-netspeed', 'full') -PassThru | Out-Null
    $serial = $null
    $deadline = (Get-Date).AddMinutes(5)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 3
        $allDevices = Get-Devices
        $rows = @($allDevices | Where-Object { $_.Kind -eq 'emulator' })
        if ($rows.Count -eq 1) {
            $serial = $rows[0].Serial
            break
        }
        if ($rows.Count -gt 1) {
            Write-Error 'Multiple emulators appeared during visible boot; pass -DeviceSerial.'
            exit 2
        }
    }

    if (-not $serial) {
        Write-Error "Emulator '$AvdName' did not connect within 5 minutes."
        exit 2
    }

    $bootDeadline = (Get-Date).AddMinutes(5)
    while ((Get-Date) -lt $bootDeadline) {
        $bootCompleted = ((& $AdbPath -s $serial shell getprop sys.boot_completed 2>$null) -join '').Trim()
        if ($bootCompleted -eq '1') { break }
        Start-Sleep -Seconds 3
    }

    $sw.Stop()
    $script:LastEmulatorReused = $false
    $script:LastEmulatorBootSeconds = [math]::Round($sw.Elapsed.TotalSeconds, 1)
    Write-Info ("visible emulator ready: {0}, bootSeconds={1:n1}" -f $serial, $script:LastEmulatorBootSeconds)
}

function Invoke-EmuColdBoot([string]$serial) {
    $avd = Get-EmulatorAvdName $serial
    if (-not $avd) {
        Write-Warn2 "stale-snapshot: could not resolve AVD name for $serial; skipping cold-boot."
        return $false
    }
    Write-Warn2 "stale-snapshot recovery: cold-booting AVD '$avd' (no-snapshot-load)."
    $emuPath = $null
    $sdkRoots = @($env:ANDROID_SDK_ROOT, $env:ANDROID_HOME, (Join-Path $env:LOCALAPPDATA 'Android\Sdk')) | Where-Object { $_ }
    foreach ($root in $sdkRoots) {
        $candidate = Join-Path $root 'emulator\emulator.exe'
        if (Test-Path $candidate) { $emuPath = $candidate; break }
    }
    if (-not $emuPath) {
        Write-Warn2 'stale-snapshot: emulator.exe not found in ANDROID_SDK_ROOT/ANDROID_HOME/LOCALAPPDATA; aborting cold-boot.'
        return $false
    }
    & $AdbPath -s $serial emu kill 2>$null | Out-Null
    Start-Sleep -Seconds 5
    Start-Process -FilePath $emuPath -ArgumentList @('-avd', $avd, '-no-snapshot-load', '-no-boot-anim') -PassThru | Out-Null
    $deadline = (Get-Date).AddMinutes(5)
    $newSerial = $null
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 4
        $devLines = @((& $AdbPath devices) | Where-Object { $_ -match '^emulator-\d+\s+device' })
        if ($devLines.Count -gt 0) {
            $newSerial = ($devLines[0] -split '\s+')[0]
            break
        }
    }
    if (-not $newSerial) {
        Write-Warn2 'stale-snapshot: emulator did not reconnect within 5 minutes.'
        return $false
    }
    $bootDeadline = (Get-Date).AddMinutes(5)
    while ((Get-Date) -lt $bootDeadline) {
        $bc = ((& $AdbPath -s $newSerial shell getprop sys.boot_completed 2>$null) -join '').Trim()
        if ($bc -eq '1') { break }
        Start-Sleep -Seconds 3
    }
    Write-Info 'stale-snapshot: cold-boot complete; settling system UI 22s before relaunch.'
    Start-Sleep -Seconds 22
    return $true
}

function Get-RemoteFastDeploymentApkHash([string]$serial) {
    $marker = 'files/.agent-loop-apk.sha256'
    $hash = (& $AdbPath -s $serial shell run-as $Package cat $marker 2>$null) -join ''
    return ($hash -as [string]).Trim()
}

function Set-RemoteFastDeploymentApkHash([string]$serial, [string]$apkHash) {
    $markerCommand = "printf '%s' '$apkHash' > files/.agent-loop-apk.sha256"
    $shellCommand = "run-as $Package sh -c '$markerCommand'"
    & $AdbPath -s $serial shell $shellCommand | Out-Host
    return $LASTEXITCODE
}

function Test-FastDeploymentInstallCurrent([string]$serial, [string]$apk) {
    if (-not (Test-Path $apk)) { return $false }

    $localHash = New-FileSha256 $apk
    $remoteHash = Get-RemoteFastDeploymentApkHash $serial
    return ($remoteHash -eq $localHash)
}

function Resolve-AndroidAssetAbi([string]$deviceAbi) {
    switch -Regex ($deviceAbi) {
        '^x86_64$' { return 'x86_64' }
        '^arm64-v8a$' { return 'arm64-v8a' }
        default { return $deviceAbi }
    }
}

function New-FastDeploymentManifestHash([string]$assetDir, [string]$machineConfig) {
    $entries = New-Object System.Collections.Generic.List[string]
    $assetRootPath = [System.IO.Path]::GetFullPath($assetDir).TrimEnd([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar)
    foreach ($file in Get-ChildItem -LiteralPath $assetDir -Recurse -File | Sort-Object FullName) {
        $filePath = [System.IO.Path]::GetFullPath($file.FullName)
        $relativePath = $filePath.Substring($assetRootPath.Length).TrimStart([System.IO.Path]::DirectorySeparatorChar, [System.IO.Path]::AltDirectorySeparatorChar).Replace('\', '/')
        $fileHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $entries.Add("$relativePath|$($file.Length)|$fileHash")
    }

    if ($machineConfig -and (Test-Path -LiteralPath $machineConfig)) {
        $machineConfigFile = Get-Item -LiteralPath $machineConfig
        $machineConfigHash = (Get-FileHash -LiteralPath $machineConfig -Algorithm SHA256).Hash.ToLowerInvariant()
        $entries.Add("machine.config|$($machineConfigFile.Length)|$machineConfigHash")
    }

    $manifestText = [string]::Join("`n", $entries)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($manifestText)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return [System.BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '').ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
}

function Get-RemoteFastDeploymentManifestHash([string]$serial, [string]$assetAbi) {
    $rootMarker = 'files/.__override__/.agent-loop-fastdeploy.sha256'
    $abiMarker = "files/.__override__/$assetAbi/.agent-loop-fastdeploy.sha256"
    $rootHash = (& $AdbPath -s $serial shell run-as $Package cat $rootMarker 2>$null) -join ''
    $abiHash = (& $AdbPath -s $serial shell run-as $Package cat $abiMarker 2>$null) -join ''
    $rootHash = ($rootHash -as [string]).Trim()
    $abiHash = ($abiHash -as [string]).Trim()
    if ($rootHash -and $rootHash -eq $abiHash) {
        return $rootHash
    }

    return $null
}

function Set-RemoteFastDeploymentManifestHash([string]$serial, [string]$assetAbi, [string]$manifestHash) {
    $markerCommand = "mkdir -p files/.__override__ files/.__override__/$assetAbi && printf '%s' '$manifestHash' > files/.__override__/.agent-loop-fastdeploy.sha256 && cp files/.__override__/.agent-loop-fastdeploy.sha256 files/.__override__/$assetAbi/.agent-loop-fastdeploy.sha256"
    $shellCommand = "run-as $Package sh -c '$markerCommand'"
    & $AdbPath -s $serial shell $shellCommand | Out-Host
    return $LASTEXITCODE
}

function Invoke-FastDeploymentSync([string]$serial, [string]$kind) {
    if ($kind -ne 'emulator') {
        Write-Error 'FastDeployment sync is emulator-only.'
        return 4
    }

    Write-Step "FastDeployment sync [$kind $serial]"
    if ($DryRun) { return 0 }
    $script:LastStepSeconds = $null
    $script:LastFastDeployCacheHit = $null
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $deviceAbi = (& $AdbPath -s $serial shell getprop ro.product.cpu.abi).Trim()
        $assetAbi = Resolve-AndroidAssetAbi $deviceAbi
        $assetRoot = Join-Path $RepoRoot "src\ScientificCalculator.Mobile\obj\Debug\net9.0-android\android\assets"
        $assetDir = Join-Path $assetRoot $assetAbi
        $machineConfig = Join-Path $assetRoot 'machine.config'
        if (-not (Test-Path $assetDir)) {
            Write-Error "FastDeployment assets missing for ABI '$deviceAbi' at $assetDir."
            return 4
        }

        $manifestHash = New-FastDeploymentManifestHash $assetDir $machineConfig
        $remoteManifestHash = Get-RemoteFastDeploymentManifestHash $serial $assetAbi
        if ($remoteManifestHash -eq $manifestHash) {
            $script:LastFastDeployCacheHit = $true
            Write-Info 'FastDeployment assets already current; skipping push.'
            return 0
        }

        $script:LastFastDeployCacheHit = $false
        $remoteTmp = '/data/local/tmp/retroscicalc-fastdeploy'
        & $AdbPath -s $serial shell rm -rf $remoteTmp | Out-Null
        & $AdbPath -s $serial shell mkdir -p $remoteTmp | Out-Null
        & $AdbPath -s $serial push "$assetDir\." $remoteTmp | Out-Host
        $pushExit = $LASTEXITCODE
        if ($pushExit -ne 0) { return $pushExit }

        if (Test-Path $machineConfig) {
            & $AdbPath -s $serial push $machineConfig "$remoteTmp/machine.config" | Out-Host
            if ($LASTEXITCODE -ne 0) { return $LASTEXITCODE }
        }

        $copyCommand = "rm -rf files/.__override__ && mkdir -p files/.__override__ files/.__override__/$assetAbi && cp -r $remoteTmp/. files/.__override__/ && cp -r $remoteTmp/. files/.__override__/$assetAbi/"
        $shellCommand = "run-as $Package sh -c '$copyCommand'"
        & $AdbPath -s $serial shell $shellCommand | Out-Host
        $copyExit = $LASTEXITCODE
        if ($copyExit -eq 0) {
            $copyExit = Set-RemoteFastDeploymentManifestHash $serial $assetAbi $manifestHash
        }
        & $AdbPath -s $serial shell rm -rf $remoteTmp | Out-Null
        return $copyExit
    }
    finally {
        $sw.Stop()
        $script:LastStepSeconds = [math]::Round($sw.Elapsed.TotalSeconds, 1)
        Write-Info ("elapsed: {0:n1}s" -f $sw.Elapsed.TotalSeconds)
    }
}

function Invoke-Launch([string]$serial, [string]$kind) {
    Write-Step "Launch [$kind $serial]"
    if ($WarmLaunch) {
        Write-Info "mode: warm launch (skip force-stop)"
    }
    else {
        Write-Info "mode: cold launch (force-stop first)"
    }
    if ($DryRun) { return 0 }
    $script:LastStepSeconds = $null
    $script:LastAndroidTotalTimeMs = $null
    $script:LastAndroidWaitTimeMs = $null
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        & $AdbPath -s $serial logcat -c | Out-Null
        if (-not $WarmLaunch) {
            & $AdbPath -s $serial shell am force-stop --user 0 $Package | Out-Null
        }
        $launchOutput = & $AdbPath -s $serial shell am start -W -n $Activity 2>&1
        $launchOutput | Out-Host
        foreach ($line in $launchOutput) {
            $text = $line -as [string]
            if ($text -match '^TotalTime:\s*(\d+)') {
                $script:LastAndroidTotalTimeMs = [int]$Matches[1]
            }
            elseif ($text -match '^WaitTime:\s*(\d+)') {
                $script:LastAndroidWaitTimeMs = [int]$Matches[1]
            }
        }
        return $LASTEXITCODE
    }
    finally {
        $sw.Stop()
        $script:LastStepSeconds = [math]::Round($sw.Elapsed.TotalSeconds, 1)
        Write-Info ("elapsed: {0:n1}s" -f $sw.Elapsed.TotalSeconds)
    }
}

function Test-LaunchFailure([string]$serial) {
    if ($DryRun) { return $null }

    Start-Sleep -Seconds 2
    $pidOutput = & $AdbPath -s $serial shell pidof $Package 2>$null
    $pidText = if ($null -eq $pidOutput) { '' } else { ($pidOutput -join '') }
    $appPid = $pidText.Trim()
    if (-not $appPid) {
        return 'App process exited after launch.'
    }

    $log = & $AdbPath -s $serial logcat -d -t 300 2>$null
    $failurePatterns = @(
        'No assemblies found',
        '.__override__',
        'Input dispatching timed out',
        'App ANR',
        "ANR in $Package"
    )
    foreach ($pattern in $failurePatterns) {
        if ($log | Select-String -SimpleMatch $pattern -Quiet) {
            return "Detected launch failure pattern: $pattern"
        }
    }

    return $null
}

function Invoke-EmbeddedFallbackRun([string]$serial, [string]$kind, [string]$reason) {
    Write-Warn2 "FastDeployment failed; falling back to Embedded Debug run."
    Write-Warn2 "reason: $reason"

    $fallback = [ordered]@{
        buildExit = $null
        installExit = $null
        launchExit = $null
        buildSeconds = $null
        installSeconds = $null
        launchSeconds = $null
        androidTotalTimeMs = $null
        androidWaitTimeMs = $null
    }

    $fallback.buildExit = Invoke-Build $kind 'Embedded'
    $fallback.buildSeconds = $script:LastStepSeconds
    if ($fallback.buildExit -ne 0) { return [pscustomobject]$fallback }

    $fallback.installExit = Invoke-Install $serial $kind
    $fallback.installSeconds = $script:LastStepSeconds
    if ($fallback.installExit -ne 0) { return [pscustomobject]$fallback }

    $fallback.launchExit = Invoke-Launch $serial $kind
    $fallback.launchSeconds = $script:LastStepSeconds
    $fallback.androidTotalTimeMs = $script:LastAndroidTotalTimeMs
    $fallback.androidWaitTimeMs = $script:LastAndroidWaitTimeMs

    return [pscustomobject]$fallback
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

function Invoke-EmulatorDeviceState([string]$serial, [string]$kind) {
    if (-not $DeviceState) {
        Write-Error '-DeviceState is required. Use fold, unfold, print, reset, or a numeric state id from print.'
        return 4
    }

    Write-Step "Device state [$kind $serial]"
    if ($DryRun) { return 0 }
    if ($kind -ne 'emulator') {
        if ($DeviceState -eq 'print') {
            & $AdbPath -s $serial shell wm size | Out-Host
            $exit = $LASTEXITCODE
            & $AdbPath -s $serial shell wm density | Out-Host
            & $AdbPath -s $serial shell getprop ro.product.model | Out-Host
            return $exit
        }
        Write-Error 'device-state changes are only allowed on emulator targets. Physical devices only support -DeviceState print.'
        return 4
    }

    if ($DeviceState -eq 'print') {
        & $AdbPath -s $serial shell cmd device_state print-states | Out-Host
        & $AdbPath -s $serial shell wm size | Out-Host
        & $AdbPath -s $serial shell wm density | Out-Host
        return $LASTEXITCODE
    }

    if ($DeviceState -eq 'fold' -or $DeviceState -eq 'unfold') {
        & $AdbPath -s $serial emu $DeviceState | Out-Host
        return $LASTEXITCODE
    }

    if ($DeviceState -eq 'reset') {
        & $AdbPath -s $serial shell cmd device_state state reset | Out-Host
        return $LASTEXITCODE
    }

    if ($DeviceState -notmatch '^\d+$') {
        Write-Error "-DeviceState must be fold, unfold, print, reset, or a numeric state id. Got: $DeviceState"
        return 4
    }

    & $AdbPath -s $serial shell cmd device_state state $DeviceState | Out-Host
    return $LASTEXITCODE
}

function Invoke-Logcat([string]$serial, [string]$kind) {
    Write-Step "Logcat [$kind $serial]"
    if ($DryRun) { return 0 }
    & $AdbPath -s $serial logcat -d -t $LogcatLines AndroidRuntime:E mono-rt:E DOTNET:E monodroid:E ActivityTaskManager:I ActivityManager:I *:S | Out-Host
    return $LASTEXITCODE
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
        Write-Step "Capture both orientations [$kind $serial]"
        if ($DryRun) {
            $captures += (Save-Capture $serial $kind 'portrait')
            $captures += (Save-Capture $serial $kind 'landscape')
            return $captures
        }
        $origAuto = (& $AdbPath -s $serial shell settings get system accelerometer_rotation).Trim()
        $origUser = (& $AdbPath -s $serial shell settings get system user_rotation).Trim()
        try {
            & $AdbPath -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
            & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
            Start-Sleep -Milliseconds 900
            $captures += (Save-Capture $serial $kind 'portrait')

            & $AdbPath -s $serial shell settings put system user_rotation 1 | Out-Null
            Start-Sleep -Milliseconds 900
            $captures += (Save-Capture $serial $kind 'landscape')
        }
        finally {
            if ($origAuto -match '^\d+$') { & $AdbPath -s $serial shell settings put system accelerometer_rotation $origAuto | Out-Null }
            if ($origUser -match '^\d+$') { & $AdbPath -s $serial shell settings put system user_rotation $origUser | Out-Null }
            Start-Sleep -Milliseconds 500
        }
    }
    elseif ($Both) {
        # emulator: lock rotation, capture both, then force the normal interactive state back.
        # The extra orientation recovery prevents agent-driven evidence capture from leaving
        # the user's visible emulator in a sideways or half-rotated state.
        $origAuto = (& $AdbPath -s $serial shell settings get system accelerometer_rotation).Trim()
        $origUser = (& $AdbPath -s $serial shell settings get system user_rotation).Trim()
        try {
            & $AdbPath -s $serial shell settings put system accelerometer_rotation 0 | Out-Null
            & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
            Start-Sleep -Milliseconds 1800
            $captures += (Save-Capture $serial $kind 'portrait')
            & $AdbPath -s $serial shell settings put system user_rotation 1 | Out-Null
            Start-Sleep -Milliseconds 1800
            $captures += (Save-Capture $serial $kind 'landscape')
        }
        finally {
            & $AdbPath -s $serial shell settings put system user_rotation 0 | Out-Null
            & $AdbPath -s $serial shell settings put system accelerometer_rotation 1 | Out-Null
            Start-Sleep -Milliseconds 400
            if ($kind -eq 'emulator') {
                Invoke-EmulatorOrientationUnlocked $serial $kind | Out-Null
            }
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
        edition     = $Edition
        warmLaunch  = [bool]$WarmLaunch
        results     = $results
        lastCapture = $captures
    }
    $payload | ConvertTo-Json -Depth 6 | Set-Content -Path $LastRunPath -Encoding UTF8
    Write-Info "state -> $LastRunPath"
}

# --- Main ------------------------------------------------------------------

if ($Action -eq 'doctor') { exit (Invoke-Doctor) }

Stop-StaleMatrixEmulatorsForVisibleLoop
Start-VisibleEmulatorIfNeeded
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
    $deployMode = Get-EffectiveDeployMode $kind
    $row = [ordered]@{
        target        = $kind
        serial        = $serial
        configuration = $cfg
        edition       = $Edition
        deployMode    = $deployMode
        apk           = (Resolve-Path -Path $apk -ErrorAction SilentlyContinue | ForEach-Object Path) -as [string]
        buildExit     = $null
        installExit   = $null
        installSkipped = $false
        launchExit    = $null
        stopExit      = $null
        uninstallExit = $null
        packagesExit  = $null
        nav3Exit      = $null
        orientationExit = $null
        deviceStateExit = $null
        logcatExit    = $null
        tapExit       = $null
        captureExit   = $null
        buildSeconds  = $null
        installSeconds = $null
        syncSeconds = $null
        fastDeployCacheHit = $null
        launchSeconds = $null
        androidTotalTimeMs = $null
        androidWaitTimeMs = $null
        fallbackUsed  = $false
        fallbackReason = $null
        fallbackBuildSeconds = $null
        fallbackInstallSeconds = $null
        fallbackSyncSeconds = $null
        fallbackLaunchSeconds = $null
        staleSnapshotRecovered = $false
        emulatorReused = $script:LastEmulatorReused
        emulatorBootSeconds = $script:LastEmulatorBootSeconds
    }

    if ($Action -eq 'run' -and $kind -eq 'emulator' -and $deployMode -eq 'FastDeployment' -and -not $DryRun) {
        if (-not (Test-PackageInstalled $serial)) {
            Write-Warn2 "$Package not installed; auto-falling back to Embedded for first install (FastDeployment first-install guard)."
            $deployMode = 'Embedded'
            $row.deployMode = 'Embedded'
            $row.fallbackUsed = $true
            $row.fallbackReason = 'FastDeployment first-install fallback: package not present on device.'
            $row.fastDeployCacheHit = $false
            $apk = Resolve-ApkForKind $kind
            $row.apk = (Resolve-Path -Path $apk -ErrorAction SilentlyContinue | ForEach-Object Path) -as [string]
        }
    }

    $modeExit = Assert-DebugDeployModeAllowed $kind
    if ($modeExit -ne 0) {
        if ($modeExit -gt $worstExit) { $worstExit = $modeExit }
        $results += [pscustomobject]$row
        continue
    }

    if ($Action -eq 'run' -and $kind -ne 'emulator') {
        Write-Error 'Fast run is emulator-only. Use -Action install -Target galaxy -Configuration Debug for quick phone checks, or -Configuration Release for store/compatibility checks.'
        if (2 -gt $worstExit) { $worstExit = 2 }
        $results += [pscustomobject]$row
        continue
    }

    if ($Action -in 'build','install','launch','run','all') {
        if ($kind -eq 'emulator' -and $Action -in 'install','launch','run','all' -and -not ($Action -eq 'launch' -and $WarmLaunch)) {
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
                $row.buildSeconds = 0
            }
            else {
                $row.buildExit = Invoke-Build $kind $deployMode
                $row.buildSeconds = $script:LastStepSeconds
                if ($row.buildExit -ne 0) { if (3 -gt $worstExit) { $worstExit = 3 }; $results += [pscustomobject]$row; continue }
            }
            $row.apk = (Resolve-Path -Path $apk -ErrorAction SilentlyContinue | ForEach-Object Path) -as [string]
        }
        if ($Action -in 'install','run','all') {
            $canSkipInstall = $Action -eq 'run' -and $kind -eq 'emulator' -and $deployMode -eq 'FastDeployment' -and (Test-FastDeploymentInstallCurrent $serial $apk)
            if ($canSkipInstall) {
                Write-Step "Install skipped [$kind $serial]"
                Write-Info 'FastDeployment APK already installed; skipping install.'
                $row.installExit = 0
                $row.installSeconds = 0
                $row.installSkipped = $true
            }
            else {
                $row.installExit = Invoke-Install $serial $kind
                $row.installSeconds = $script:LastStepSeconds
                if ($row.installExit -eq 0 -and $Action -eq 'run' -and $kind -eq 'emulator' -and $deployMode -eq 'FastDeployment') {
                    $apkHash = New-FileSha256 $apk
                    $markerExit = Set-RemoteFastDeploymentApkHash $serial $apkHash
                    if ($markerExit -ne 0) {
                        Write-Warn2 "FastDeployment APK marker update failed with exit $markerExit; install skip will be unavailable next run."
                    }
                }
            }
            if ($row.installExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 }; $results += [pscustomobject]$row; continue }
            if ($Action -eq 'run' -and $deployMode -eq 'FastDeployment') {
                $syncExit = Invoke-FastDeploymentSync $serial $kind
                $row.syncSeconds = $script:LastStepSeconds
                $row.fastDeployCacheHit = $script:LastFastDeployCacheHit
                if ($syncExit -ne 0) {
                    $row.fallbackUsed = $true
                    $row.fallbackReason = "FastDeployment sync failed with exit $syncExit."
                    $fallback = Invoke-EmbeddedFallbackRun $serial $kind $row.fallbackReason
                    $row.buildExit = $fallback.buildExit
                    $row.installExit = $fallback.installExit
                    $row.launchExit = $fallback.launchExit
                    $row.fallbackBuildSeconds = $fallback.buildSeconds
                    $row.fallbackInstallSeconds = $fallback.installSeconds
                    $row.fallbackLaunchSeconds = $fallback.launchSeconds
                    $row.androidTotalTimeMs = $fallback.androidTotalTimeMs
                    $row.androidWaitTimeMs = $fallback.androidWaitTimeMs
                    if ($row.launchExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
                    $results += [pscustomobject]$row
                    continue
                }
            }
        }
        if ($Action -in 'launch','run','all') {
            $row.launchExit = Invoke-Launch $serial $kind
            $row.launchSeconds = $script:LastStepSeconds
            $row.androidTotalTimeMs = $script:LastAndroidTotalTimeMs
            $row.androidWaitTimeMs = $script:LastAndroidWaitTimeMs
            if ($kind -eq 'emulator' -and -not $row.staleSnapshotRecovered -and ($row.launchSeconds -ne $null) -and ($row.launchSeconds -gt 20)) {
                Write-Warn2 ("Launch took {0:n1}s (>20s); suspected stale snapshot. Attempting cold-boot recovery (1x)." -f $row.launchSeconds)
                if (Invoke-EmuColdBoot $serial) {
                    $row.staleSnapshotRecovered = $true
                    if ($Action -in 'install','run','all') {
                        & $AdbPath -s $serial install --no-incremental -r $apk | Out-Null
                    }
                    $row.launchExit = Invoke-Launch $serial $kind
                    $row.launchSeconds = $script:LastStepSeconds
                    $row.androidTotalTimeMs = $script:LastAndroidTotalTimeMs
                    $row.androidWaitTimeMs = $script:LastAndroidWaitTimeMs
                }
            }
            if ($Action -eq 'run' -and $deployMode -eq 'FastDeployment') {
                $failureReason = Test-LaunchFailure $serial
                if ($failureReason) {
                    $row.fallbackUsed = $true
                    $row.fallbackReason = $failureReason
                    $fallback = Invoke-EmbeddedFallbackRun $serial $kind $failureReason
                    $row.buildExit = $fallback.buildExit
                    $row.installExit = $fallback.installExit
                    $row.launchExit = $fallback.launchExit
                    $row.fallbackBuildSeconds = $fallback.buildSeconds
                    $row.fallbackInstallSeconds = $fallback.installSeconds
                    $row.fallbackLaunchSeconds = $fallback.launchSeconds
                    $row.androidTotalTimeMs = $fallback.androidTotalTimeMs
                    $row.androidWaitTimeMs = $fallback.androidWaitTimeMs
                }
            }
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
    elseif ($Action -eq 'device-state') {
        $row.deviceStateExit = Invoke-EmulatorDeviceState $serial $kind
        if ($row.deviceStateExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
    }
    elseif ($Action -eq 'logcat') {
        $row.logcatExit = Invoke-Logcat $serial $kind
        if ($row.logcatExit -ne 0) { if (4 -gt $worstExit) { $worstExit = 4 } }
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
    Write-Host ("    {0,-9} {1,-18} cfg={2,-7} mode={3,-14} build={4} install={5} launch={6} stop={7} uninstall={8} packages={9} nav3={10} orientation={11} deviceState={12} logcat={13} tap={14} capture={15}" -f `
        $r.target, $r.serial, $r.configuration, $r.deployMode, $r.buildExit, $r.installExit, $r.launchExit, $r.stopExit, $r.uninstallExit, $r.packagesExit, $r.nav3Exit, $r.orientationExit, $r.deviceStateExit, $r.logcatExit, $r.tapExit, $r.captureExit)
    if ($null -ne $r.buildSeconds -or $null -ne $r.installSeconds -or $null -ne $r.syncSeconds -or $null -ne $r.launchSeconds) {
        Write-Host ("      timing: build={0} install={1} sync={2} launch={3}" -f (Format-StepSeconds $r.buildSeconds), (Format-StepSeconds $r.installSeconds), (Format-StepSeconds $r.syncSeconds), (Format-StepSeconds $r.launchSeconds)) -ForegroundColor DarkGray
    }
    if ($r.installSkipped) {
        Write-Host '      installSkipped: true' -ForegroundColor DarkGray
    }
    if ($null -ne $r.fastDeployCacheHit) {
        Write-Host ("      fastDeployCacheHit: {0}" -f $r.fastDeployCacheHit) -ForegroundColor DarkGray
    }
    if ($null -ne $r.androidTotalTimeMs -or $null -ne $r.androidWaitTimeMs) {
        Write-Host ("      android: TotalTime={0}ms WaitTime={1}ms" -f $r.androidTotalTimeMs, $r.androidWaitTimeMs) -ForegroundColor DarkGray
    }
    if ($r.fallbackUsed) {
        Write-Host ("      fallback: used reason={0}" -f $r.fallbackReason) -ForegroundColor Yellow
        Write-Host ("      fallback timing: build={0} install={1} sync={2} launch={3}" -f (Format-StepSeconds $r.fallbackBuildSeconds), (Format-StepSeconds $r.fallbackInstallSeconds), (Format-StepSeconds $r.fallbackSyncSeconds), (Format-StepSeconds $r.fallbackLaunchSeconds)) -ForegroundColor DarkGray
    }
    if ($r.apk) { Write-Host "      apk: $($r.apk)" -ForegroundColor DarkGray }
}
if ($captures) {
    Write-Host '    captures:' -ForegroundColor DarkGray
    foreach ($c in $captures) { if ($c) { Write-Host "      $c" -ForegroundColor DarkGray } }
}

exit $worstExit
