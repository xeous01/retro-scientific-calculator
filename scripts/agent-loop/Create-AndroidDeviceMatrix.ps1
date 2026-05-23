[CmdletBinding()]
param(
    [string]$ManifestPath,
    [switch]$DryRun,
    [switch]$Force
)

# Create AVDs for the Android device matrix.
# AVDs are stored inside the project folder via ANDROID_AVD_HOME redirect.
# Idempotent: existing AVDs are detected via <RepoRoot>\.android-device-matrix\<avdName>.ini.

$ErrorActionPreference = 'Stop'

function Patch-AvdConfig {
    param(
        [Parameter(Mandatory)][string]$AvdDataDir,
        [Parameter(Mandatory)][object]$Entry
    )
    $cfg = Join-Path $AvdDataDir 'config.ini'
    if (-not (Test-Path $cfg)) {
        Write-Host "    WARN: config.ini missing at $cfg; skipping patch."
        return
    }
    $lines = Get-Content $cfg
    # `ncore` is optional in manifest (defaults to 4 for Compact bucket). Fold/tablet/high-density
    # entries declare ncore=6 to avoid SystemUI ANR under boot+install load (see plan + SSOT).
    $ncore = if ($Entry.PSObject.Properties.Match('ncore').Count -gt 0 -and $Entry.ncore) { [int]$Entry.ncore } else { 4 }
    $map = [ordered]@{
        'hw.lcd.width'    = [string]$Entry.lcdWidth
        'hw.lcd.height'   = [string]$Entry.lcdHeight
        'hw.lcd.density'  = [string]$Entry.density
        'hw.ramSize'      = "$($Entry.ramMb)M"
        'vm.heapSize'     = "$($Entry.heapMb)M"
        'hw.cpu.ncore'    = [string]$ncore
        'hw.gpu.enabled'  = 'yes'
        'hw.gpu.mode'     = 'host'
    }
    $seen = @{}
    $newLines = foreach ($line in $lines) {
        $matched = $false
        foreach ($key in $map.Keys) {
            if ($line -match "^\s*$([regex]::Escape($key))\s*=") {
                $seen[$key] = $true
                $matched = $true
                "$key = $($map[$key])"
                break
            }
        }
        if (-not $matched) { $line }
    }
    foreach ($key in $map.Keys) {
        if (-not $seen.ContainsKey($key)) {
            $newLines += "$key = $($map[$key])"
        }
    }
    Set-Content -LiteralPath $cfg -Value $newLines -Encoding ASCII
    Write-Host ("    patched config.ini (lcd={0}x{1}@{2}dpi, ram={3}M, heap={4}M, ncore={5})" -f $Entry.lcdWidth, $Entry.lcdHeight, $Entry.density, $Entry.ramMb, $Entry.heapMb, $ncore)
}

function Resolve-SdkRoot {
    if ($env:ANDROID_HOME -and (Test-Path $env:ANDROID_HOME)) { return $env:ANDROID_HOME }
    if ($env:ANDROID_SDK_ROOT -and (Test-Path $env:ANDROID_SDK_ROOT)) { return $env:ANDROID_SDK_ROOT }
    $candidate = Join-Path $env:LOCALAPPDATA 'Android\Sdk'
    if (Test-Path $candidate) { return $candidate }
    throw 'Android SDK not found. Set ANDROID_HOME or install to %LOCALAPPDATA%\Android\Sdk.'
}

function Find-Tool([string]$sdkRoot, [string]$relative) {
    $candidate = Join-Path $sdkRoot $relative
    if (Test-Path $candidate) { return $candidate }
    return $null
}

# ---- main ----

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $ManifestPath) {
    $ManifestPath = Join-Path $PSScriptRoot 'android-device-matrix.json'
}
if (-not (Test-Path $ManifestPath)) {
    throw "Manifest not found: $ManifestPath"
}

$AvdHome = Join-Path $RepoRoot '.android-device-matrix'
if (-not (Test-Path $AvdHome)) {
    New-Item -ItemType Directory -Path $AvdHome | Out-Null
}
$env:ANDROID_AVD_HOME = $AvdHome
Write-Host "ANDROID_AVD_HOME = $AvdHome"

$SdkRoot = Resolve-SdkRoot
Write-Host "ANDROID_HOME     = $SdkRoot"

$AvdManager = Find-Tool $SdkRoot 'cmdline-tools\latest\bin\avdmanager.bat'
if (-not $AvdManager) { $AvdManager = Find-Tool $SdkRoot 'cmdline-tools\12.0\bin\avdmanager.bat' }
if (-not $AvdManager) { $AvdManager = Find-Tool $SdkRoot 'tools\bin\avdmanager.bat' }
if (-not $AvdManager) {
    throw 'avdmanager not found. Install Android command-line tools.'
}
Write-Host "avdmanager       = $AvdManager"
Write-Host ''

$manifest = Get-Content $ManifestPath -Raw | ConvertFrom-Json
Write-Host "Manifest: $($manifest.Count) entries"
Write-Host ''

$created = 0
$existing = 0
$failed = 0

foreach ($entry in $manifest) {
    $slug = $entry.slug
    $avd = $entry.avdName
    $iniPath = Join-Path $AvdHome ($avd + '.ini')
    $avdDataDir = Join-Path $AvdHome ($avd + '.avd')
    $exists = (Test-Path $iniPath) -and (Test-Path $avdDataDir)

    Write-Host "==> $slug ($avd)"
    Write-Host "    lcd=$($entry.lcdWidth)x$($entry.lcdHeight) density=$($entry.density)"
    Write-Host "    image=$($entry.systemImage)"
    Write-Host "    device=$($entry.deviceProfile)"

    if ($exists -and -not $Force) {
        Write-Host '    status: already exists (patching config only)'
        $existing++
        Patch-AvdConfig -AvdDataDir $avdDataDir -Entry $entry
        Write-Host ''
        continue
    }

    if ($DryRun) {
        Write-Host '    status: would create (DryRun)'
        Write-Host ''
        continue
    }

    if ($exists -and $Force) {
        Write-Host '    Force flag set; removing existing AVD before recreate.'
        Remove-Item -LiteralPath $iniPath -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $avdDataDir -Recurse -Force -ErrorAction SilentlyContinue
    }

    try {
        Write-Host "    invoking: avdmanager create avd -n $avd -k $($entry.systemImage) -d $($entry.deviceProfile) --force"
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = $AvdManager
        # Quote the system image to protect its semicolons.
        $psi.Arguments = "create avd -n $avd -k `"$($entry.systemImage)`" -d $($entry.deviceProfile) --force"
        $psi.UseShellExecute = $false
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        $psi.CreateNoWindow = $true
        $proc = [System.Diagnostics.Process]::Start($psi)
        $proc.StandardInput.Close()  # signal EOF so avdmanager doesn't wait for prompt input
        $stdoutAll = $proc.StandardOutput.ReadToEnd()
        $stderrAll = $proc.StandardError.ReadToEnd()
        $proc.WaitForExit()

        if ($proc.ExitCode -ne 0) {
            Write-Host "    avdmanager failed (exit $($proc.ExitCode)):"
            if ($stdoutAll) { Write-Host "    stdout:`n$stdoutAll" }
            if ($stderrAll) { Write-Host "    stderr:`n$stderrAll" }
            $failed++
            Write-Host ''
            continue
        }

        if (-not (Test-Path $iniPath)) {
            Write-Host "    ERROR: avd ini missing at $iniPath after create."
            $failed++
            Write-Host ''
            continue
        }

        Patch-AvdConfig -AvdDataDir $avdDataDir -Entry $entry
        Write-Host '    status: created and configured'
        $created++
    }
    catch {
        Write-Host "    FAILED: $_"
        $failed++
    }
    finally {
        Write-Host ''
    }
}

Write-Host '==> Summary'
Write-Host "    Created: $created"
Write-Host "    Existing (skipped/patched): $existing"
Write-Host "    Failed: $failed"
Write-Host "    AVD home: $AvdHome"

# Verify AVDs landed inside the project folder (not user home).
$userHomeStrayAvds = @()
$homeAvdRoot = Join-Path $env:USERPROFILE '.android\avd'
foreach ($entry in $manifest) {
    $strayIni = Join-Path $homeAvdRoot ($entry.avdName + '.ini')
    if (Test-Path $strayIni) { $userHomeStrayAvds += $strayIni }
}
if ($userHomeStrayAvds.Count -gt 0) {
    Write-Host ''
    Write-Host '⚠️  Stray matrix AVDs found in user home (ANDROID_AVD_HOME ignored by avdmanager?):'
    $userHomeStrayAvds | ForEach-Object { Write-Host "    $_" }
    Write-Host '    Please delete these and rerun, or report ANDROID_AVD_HOME issue.'
    exit 4
}

if ($failed -gt 0) { exit 4 }
exit 0
