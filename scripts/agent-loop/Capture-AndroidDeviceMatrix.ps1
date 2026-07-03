[CmdletBinding()]
param(
    [string]$ManifestPath,
    [string]$Apk,
    [string[]]$Slugs,
    [string]$SeedDisplayValue = '1234567890',
    [switch]$StressMemoryHistory,
    [switch]$DryRun,
    [switch]$Headed,
    [switch]$IncludeBaseline,
    [switch]$FastMatrix
)

# By default the matrix runs each AVD HEADLESS (`-no-window`) so it does not pop GUI windows
# over the user's desktop. The matrix is a fully unattended pipeline (boot -> install -> launch
# -> capture -> kill), so the GUI is not needed. Use `-Headed` to override for debugging — that
# brings the standard windowed emulator back for the run.

# Orchestrate matrix capture across all selected AVDs defined in the manifest.
# Use -Slugs for subset runs such as Galaxy S22 -> pixel_7a_compact.
# The protected S22 Ultra baseline folder is never overwritten by this matrix.
# The galaxy_s22_ultra_user AVD is still captured as current-code comparison evidence.
# For each AVD:
#   - kill any running emulator
#   - cold-boot target AVD (no-snapshot-load)
#   - wait sys.boot_completed=1 + 22s system-UI settle
#   - install APK, launch app, dismiss ANR/coachmark
#   - capture portrait + landscape via Deploy-AndCapture.ps1 -Both
#   - dump UI tree + extract DisplayPanel / key bounds → meta.json
#   - record dp size from `wm size` / `wm density`
#   - kill emulator
# Writes per-AVD results to android-device-matrix-runlog.json under today's evidence folder.
# Once preflight has passed, per-AVD failures are recorded and the script continues to the next AVD.

$ErrorActionPreference = 'Stop'

# ---- helpers ----

function Find-SdkRoot {
    if ($env:ANDROID_HOME -and (Test-Path $env:ANDROID_HOME)) { return $env:ANDROID_HOME }
    if ($env:ANDROID_SDK_ROOT -and (Test-Path $env:ANDROID_SDK_ROOT)) { return $env:ANDROID_SDK_ROOT }
    $candidate = Join-Path $env:LOCALAPPDATA 'Android\Sdk'
    if (Test-Path $candidate) { return $candidate }
    throw 'Android SDK not found.'
}

function Get-SdkTool([string]$sdkRoot, [string[]]$relatives) {
    foreach ($rel in $relatives) {
        $candidate = Join-Path $sdkRoot $rel
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

function Wait-Boot([string]$adb, [string]$serial, [int]$timeoutSec = 300) {
    $deadline = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $deadline) {
        $val = (& $adb -s $serial shell getprop sys.boot_completed 2>$null)
        if ($val) { $val = $val.Trim() }
        if ($val -eq '1') { return $true }
        Start-Sleep -Seconds 5
    }
    return $false
}

function Dismiss-Anr([string]$adb, [string]$serial) {
    # Wait button is approximately at center horizontally, slightly below middle vertically.
    # Try multiple plausible coordinates because layout depends on screen size.
    & $adb -s $serial shell input tap 540 1170 2>$null | Out-Null
    Start-Sleep -Milliseconds 800
    & $adb -s $serial shell input tap 540 760 2>$null | Out-Null
    Start-Sleep -Milliseconds 800
    & $adb -s $serial shell input keyevent KEYCODE_BACK 2>$null | Out-Null
}

# --- uiautomator dump cache (A1 from plan: limit dump frequency to avoid SystemUI ANR feedback loop) ---
$script:LastDumpTimestamp = @{}   # serial -> [datetime] last dump
$script:LastDumpPath = @{}        # serial -> [string] cached XML path
$script:DumpCallCount = @{}       # serial -> [int] running tally (for diagnostic)

function Get-UiDump([string]$adb, [string]$serial, [int]$minIntervalSec = 8, [switch]$Force) {
    # Returns a path to the latest UI dump XML for $serial. If the last dump was within
    # $minIntervalSec, the cached file path is returned without doing a fresh dump.
    # Use -Force when you must have a fresh dump (e.g. immediately after a tap to confirm state).
    $now = Get-Date
    $tmpXml = Join-Path $env:TEMP "ui-cache-$serial.xml"
    $last = $script:LastDumpTimestamp[$serial]
    $cacheValid = ($null -ne $last) -and ((($now - $last).TotalSeconds) -lt $minIntervalSec) -and (Test-Path $tmpXml)
    if ($cacheValid -and -not $Force) {
        return $tmpXml
    }
    $prevEAP = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        try { & $adb -s $serial shell uiautomator dump /sdcard/agent-loop-uicache.xml *>$null } catch {}
        try { & $adb -s $serial pull /sdcard/agent-loop-uicache.xml $tmpXml *>$null } catch {}
    }
    finally { $ErrorActionPreference = $prevEAP }
    $script:LastDumpTimestamp[$serial] = $now
    $script:LastDumpPath[$serial] = $tmpXml
    if (-not $script:DumpCallCount.ContainsKey($serial)) { $script:DumpCallCount[$serial] = 0 }
    $script:DumpCallCount[$serial]++
    if (Test-Path $tmpXml) { return $tmpXml }
    return $null
}

function Reset-UiDumpCache([string]$serial) {
    # Called between AVDs so stale paths from a killed emulator don't bleed over.
    $script:LastDumpTimestamp.Remove($serial) | Out-Null
    $script:LastDumpPath.Remove($serial) | Out-Null
    $script:DumpCallCount.Remove($serial) | Out-Null
}

function Start-TimingStage([System.Collections.IDictionary]$timings, [string]$name) {
    $now = Get-Date
    $timings["${name}Start"] = $now.ToString('o')
    return $now
}

function Stop-TimingStage([System.Collections.IDictionary]$timings, [string]$name, [datetime]$start) {
    $now = Get-Date
    $timings["${name}End"] = $now.ToString('o')
    $timings["${name}Seconds"] = [math]::Round(($now - $start).TotalSeconds, 1)
}

function Add-TimingInstant([System.Collections.IDictionary]$timings, [string]$name) {
    $timings[$name] = (Get-Date).ToString('o')
}

function Get-FileSha256([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
}

function Invoke-ProcessLinesWithTimeout([string]$filePath, [string[]]$arguments, [int]$timeoutSec = 10) {
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $filePath
    foreach ($argument in $arguments) {
        [void]$psi.ArgumentList.Add($argument)
    }
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $psi
    try {
        [void]$process.Start()
        if (-not $process.WaitForExit($timeoutSec * 1000)) {
            try { $process.Kill($true) } catch {}
            return $null
        }
        $stdout = $process.StandardOutput.ReadToEnd()
        if ([string]::IsNullOrWhiteSpace($stdout)) { return @() }
        return @($stdout -split "`r?`n" | Where-Object { $_ -ne '' })
    }
    finally {
        $process.Dispose()
    }
}

function Invoke-AdbLinesWithTimeout([string]$adb, [string[]]$arguments, [int]$timeoutSec = 10) {
    return Invoke-ProcessLinesWithTimeout $adb $arguments $timeoutSec
}

function Get-AdbDeviceRows([string]$adb, [int]$timeoutSec = 8) {
    $out = Invoke-AdbLinesWithTimeout $adb @('devices') $timeoutSec
    if ($null -eq $out) {
        return [pscustomobject]@{
            timedOut = $true
            rows = @()
            raw = @()
        }
    }

    $rows = @()
    foreach ($line in $out) {
        if ($line -match '^(emulator-\d+)\s+(\S+)') {
            $rows += [pscustomobject]@{
                serial = $Matches[1]
                state = $Matches[2]
                raw = $line
            }
        }
    }

    [pscustomobject]@{
        timedOut = $false
        rows = @($rows)
        raw = @($out)
    }
}

function Get-MatrixOwnedEmulatorProcesses {
    $processes = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue | Where-Object {
        ($_.Name -match '^(emulator|qemu-system).*\.exe$') -and
        ($_.CommandLine -like '*DeviceMatrix_*')
    })

    return @($processes | ForEach-Object {
        [pscustomobject]@{
            pid = $_.ProcessId
            name = $_.Name
            commandLine = $_.CommandLine
        }
    })
}

function Stop-MatrixOwnedEmulatorProcesses([string]$reason) {
    $processes = @(Get-MatrixOwnedEmulatorProcesses)
    if ($processes.Count -eq 0) { return @() }

    Write-Host "    raw matrix process cleanup [$reason]: stopping $($processes.Count) process(es)"
    foreach ($proc in $processes) {
        Write-Host "      kill pid=$($proc.pid) $($proc.name)"
        try { Stop-Process -Id $proc.pid -Force -ErrorAction SilentlyContinue } catch {}
    }
    Start-Sleep -Seconds 2
    return @($processes)
}

function Get-Focus([string]$adb, [string]$serial) {
    # Cheap window focus check (no uiautomator dump). Returns the mCurrentFocus line text.
    $line = ((& $adb -s $serial shell dumpsys window) | Select-String 'mCurrentFocus' | Select-Object -First 1)
    if ($line) { return $line.ToString() }
    return ''
}

function Get-EmulatorAvdName([string]$adb, [string]$serial) {
    $out = Invoke-ProcessLinesWithTimeout $adb @('-s', $serial, 'emu', 'avd', 'name') 6
    if ($null -eq $out) { return $null }
    $lines = @($out | Where-Object { $_ -and ($_ -notmatch '^OK$') })
    if ($lines.Count -eq 0) { return $null }
    return ($lines[0].ToString()).Trim()
}

function Find-RunningAvdSerial([string]$adb, [string]$avdName) {
    $deviceState = Get-AdbDeviceRows $adb 8
    if ($deviceState.timedOut) { return $null }
    foreach ($device in @($deviceState.rows | Where-Object { $_.state -eq 'device' })) {
        $candidateAvd = Get-EmulatorAvdName $adb $device.serial
        if ($candidateAvd -eq $avdName) { return $device.serial }
    }
    return $null
}

function Stop-ConnectedEmulatorsForMatrix([string]$adb, [string]$reason) {
    $deviceState = Get-AdbDeviceRows $adb 8
    if ($deviceState.timedOut) {
        Write-Host "    WARNING: adb devices timed out during cleanup [$reason]; using raw DeviceMatrix_* process cleanup"
        Stop-MatrixOwnedEmulatorProcesses "adb-timeout-$reason" | Out-Null
        return
    }

    $existing = @($deviceState.rows | Where-Object { $_.state -in @('device', 'offline') })
    if ($existing.Count -eq 0) { return }

    Write-Host "    emulator cleanup [$reason]: stopping $($existing.Count) connected emulator(s)"
    foreach ($device in $existing) {
        $serial = $device.serial
        $avdName = Get-EmulatorAvdName $adb $serial
        if ($avdName) {
            Write-Host "      kill $serial ($($device.state), $avdName)"
        } else {
            Write-Host "      kill $serial ($($device.state))"
        }
        try { & $adb -s $serial emu kill 2>$null | Out-Null } catch {}
    }

    $deadline = (Get-Date).AddSeconds(45)
    do {
        Start-Sleep -Seconds 3
        $remainingState = Get-AdbDeviceRows $adb 8
        if ($remainingState.timedOut) {
            $remaining = @('adb_devices_timeout')
        } else {
            $remaining = @($remainingState.rows | Where-Object { $_.state -in @('device', 'offline') })
        }
    } while ($remaining.Count -gt 0 -and (Get-Date) -lt $deadline)

    if ($remaining.Count -gt 0) {
        Write-Host "    WARNING: emulator cleanup [$reason] still sees $($remaining.Count) emulator(s); killing matrix-owned raw emulator/qemu processes"
        Stop-MatrixOwnedEmulatorProcesses "connected-cleanup-timeout-$reason" | Out-Null
        Start-Sleep -Seconds 3
    }
}

function Test-SurfaceFlingerReady([string]$adb, [string]$serial) {
    $sfOut = (& $adb -s $serial shell dumpsys SurfaceFlinger 2>&1 | Out-String)
    return ($sfOut -match 'GLES:')
}

function Wait-SystemStable {
    param(
        [Parameter(Mandatory)] [string]$adb,
        [Parameter(Mandatory)] [string]$serial,
        [string]$Phase = 'pre-capture',
        [switch]$RequireAppFocus,
        [int]$CleanSamples = 3,
        [int]$TimeoutSec = 120
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    $clean = 0
    while ((Get-Date) -lt $deadline) {
        $focus = Get-Focus $adb $serial
        if ($focus -match 'Application Not Responding|systemui') {
            Write-Host "      stability gate [$Phase]: ANR focus detected; waiting for recovery"
            Handle-SystemUiAnr $adb $serial | Out-Null
            $clean = 0
            Start-Sleep -Seconds 3
            continue
        }
        if (-not (Test-SurfaceFlingerReady $adb $serial)) {
            Write-Host "      stability gate [$Phase]: SurfaceFlinger not ready"
            $clean = 0
            Start-Sleep -Seconds 5
            continue
        }
        if ($RequireAppFocus -and $focus -notmatch 'com\.silverbell\.retroscicalc') {
            Write-Host "      stability gate [$Phase]: waiting for app focus: $focus"
            $clean = 0
            Start-Sleep -Seconds 3
            continue
        }

        $clean++
        if ($clean -ge $CleanSamples) {
            Write-Host "      stability gate [$Phase]: clean for $CleanSamples samples"
            return $true
        }
        Start-Sleep -Seconds 3
    }

    Write-Host "      WARNING: stability gate [$Phase] did not reach $CleanSamples clean samples within ${TimeoutSec}s"
    return $false
}

function Wait-PostBootSmartSettle {
    param(
        [Parameter(Mandatory)] [string]$adb,
        [Parameter(Mandatory)] [string]$serial,
        [int]$MaxSeconds = 22
    )

    $start = Get-Date
    Write-Host "    boot complete; smart-settling system UI (max ${MaxSeconds}s)..."
    $ready = Wait-SystemStable -adb $adb -serial $serial -Phase 'post-boot/smart-settle' -CleanSamples 1 -TimeoutSec $MaxSeconds
    $elapsed = [math]::Round(((Get-Date) - $start).TotalSeconds, 1)
    if ($ready) {
        Write-Host ("    smart settle passed after {0:n1}s" -f $elapsed)
        return $true
    }

    Write-Host ("    smart settle reached cap after {0:n1}s; continuing to existing pre-install stability gate" -f $elapsed)
    return $false
}

function Handle-SystemUiAnr([string]$adb, [string]$serial) {
    # A2 from plan: when System UI ANR is detected, WAIT first (give SystemUI thread time to recover)
    # before tapping 'Wait'. The 'Wait' tap only buys a 5s grace and triggers the dialog to re-appear,
    # creating a dismiss-ANR-dismiss feedback loop. A 30s pause without dump/tap usually lets the
    # underlying backlog clear and the dialog auto-dismiss.
    $focus = Get-Focus $adb $serial
    if ($focus -notmatch 'Application Not Responding|systemui' -and $focus -notmatch 'launcher\.NexusLauncher') {
        return $true
    }
    for ($round = 1; $round -le 2; $round++) {
        Write-Host ("      ANR detected (round {0}); waiting 30s without tapping..." -f $round)
        Start-Sleep -Seconds 30
        $focus = Get-Focus $adb $serial
        if ($focus -notmatch 'Application Not Responding') {
            Write-Host ("      ANR cleared after wait (round {0})" -f $round)
            return $true
        }
        Write-Host ("      ANR still present after wait; tapping 'Wait' as last resort (round {0})" -f $round)
        # Fresh dump justified here (we waited 30s and need current bounds).
        $xmlPath = Get-UiDump $adb $serial -Force
        if ($xmlPath -and (Test-Path $xmlPath)) {
            try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch { $xml = $null }
            if ($xml) {
                foreach ($node in $xml.SelectNodes('//node')) {
                    if ($node.GetAttribute('clickable') -ne 'true') { continue }
                    $label = $node.GetAttribute('text'); if (-not $label) { $label = $node.GetAttribute('content-desc') }
                    if ($label -notmatch '^(Wait|WAIT)$') { continue }
                    $bounds = $node.GetAttribute('bounds')
                    if ($bounds -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
                        $cx = [int](([int]$matches[1] + [int]$matches[3]) / 2)
                        $cy = [int](([int]$matches[2] + [int]$matches[4]) / 2)
                        Write-Host ("      tap 'Wait' at $cx,$cy")
                        try { & $adb -s $serial shell input tap $cx $cy *>$null } catch {}
                        Start-Sleep -Seconds 3
                        break
                    }
                }
            }
        }
    }
    $focus = Get-Focus $adb $serial
    if ($focus -match 'Application Not Responding') {
        Write-Host '      WARNING: ANR persists after 2 wait rounds + 2 Wait taps.'
        return $false
    }
    return $true
}

function Dismiss-SystemDialogs([string]$adb, [string]$serial) {
    # Tap permission / coachmark dialogs using the dump cache. Avoids the previous 3-pass loop
    # that re-dumped every iteration and could itself trigger SystemUI ANR.
    $prevEAP = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $patterns = @(
            '^Allow$', '^ALLOW$', '^OK$', '^Ok$',
            'Always allow', 'Got it', 'GOT IT',
            "Don't ask again",
            'Continue', 'CONTINUE',
            'Done', 'DONE',
            # 한국어 (ko-KR 매트릭스): 코치마크 "확인", 권한 "허용/항상 허용", "계속/완료".
            '^확인$', '^허용$', '항상 허용', '^계속$', '^완료$', '다시 묻지 않음'
        )
        # Note: 'Wait' is intentionally removed from this list. SystemUI-ANR Wait taps are
        # handled by Handle-SystemUiAnr (with 30s settle), not by this dialog dismiss path.
        $xmlPath = Get-UiDump $adb $serial
        if (-not $xmlPath) { return }
        try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch { return }
        foreach ($node in $xml.SelectNodes('//node')) {
            $text = $node.GetAttribute('text')
            $desc = $node.GetAttribute('content-desc')
            $rid = $node.GetAttribute('resource-id')
            $clickable = $node.GetAttribute('clickable')
            if ($clickable -ne 'true') { continue }
            $label = if ($text) { $text } else { $desc }
            # resource-id 매칭이 locale 무관 (Tap-SciToggle 패턴). 코치마크 "확인"은 :id/Coachmark_Got_It.
            $matched = ($rid -like '*:id/Coachmark_Got_It')
            if (-not $matched -and $label) {
                foreach ($p in $patterns) { if ($label -match $p) { $matched = $true; break } }
            }
            if (-not $matched) { continue }
            if (-not $label) { $label = $rid }
            $bounds = $node.GetAttribute('bounds')
            if ($bounds -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
                $cx = [int](([int]$matches[1] + [int]$matches[3]) / 2)
                $cy = [int](([int]$matches[2] + [int]$matches[4]) / 2)
                Write-Host ("      dismiss: tap '$label' at $cx,$cy")
                try { & $adb -s $serial shell input tap $cx $cy *>$null } catch {}
                Start-Sleep -Milliseconds 500
            }
        }
    }
    finally {
        $ErrorActionPreference = $prevEAP
    }
}

function Tap-SciToggle([string]$adb, [string]$serial) {
    # SCI 토글 버튼을 찾는다. resource-id 매칭이 가장 robust — content-desc는 locale에 따라 바뀐다
    # (한국어 매트릭스에서 "공학용 함수 켜기/끄기"로 바뀌어 영어 매칭이 실패하는 회귀가 2026-05-29에 발견됨).
    # resource-id `*:id/Toolbar_Sci` 는 x:Name 기반이라 locale 무관.
    $xmlPath = Get-UiDump $adb $serial -Force
    if (-not $xmlPath) { return $false }
    try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch { return $false }
    foreach ($node in $xml.SelectNodes('//node')) {
        if ($node.GetAttribute('clickable') -ne 'true') { continue }
        $rid = $node.GetAttribute('resource-id')
        $cdesc = $node.GetAttribute('content-desc')
        $isSci = ($rid -like '*:id/Toolbar_Sci') `
            -or ($cdesc -eq 'Toggle scientific functions') `
            -or ($cdesc -eq '공학용 함수 켜기/끄기')
        if (-not $isSci) { continue }
        $bounds = $node.GetAttribute('bounds')
        if ($bounds -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
            $cx = [int](([int]$matches[1] + [int]$matches[3]) / 2)
            $cy = [int](([int]$matches[2] + [int]$matches[4]) / 2)
            Write-Host "      sci toggle: tap $cx,$cy"
            try { & $adb -s $serial shell input tap $cx $cy *>$null } catch {}
            Start-Sleep -Milliseconds 800
            return $true
        }
    }

    return $false
}

function Format-SeedDisplayValue([string]$value) {
    if ([string]::IsNullOrWhiteSpace($value)) { return '' }
    $digitsOnly = ($value -replace '[^\d]', '')
    if ([string]::IsNullOrWhiteSpace($digitsOnly)) { return $value }
    $chars = $digitsOnly.ToCharArray()
    [array]::Reverse($chars)
    $reversed = -join $chars
    $groups = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $reversed.Length; $i += 3) {
        $len = [math]::Min(3, $reversed.Length - $i)
        $groups.Add($reversed.Substring($i, $len))
    }
    $formattedGroups = @()
    foreach ($group in $groups) {
        $groupChars = $group.ToCharArray()
        [array]::Reverse($groupChars)
        $formattedGroups += (-join $groupChars)
    }
    [array]::Reverse($formattedGroups)
    return ($formattedGroups -join ',')
}

function Get-DisplayDigits([string]$adb, [string]$serial) {
    $xmlPath = Get-UiDump $adb $serial -Force
    if (-not $xmlPath -or -not (Test-Path -LiteralPath $xmlPath)) { return '' }
    try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch { return '' }
    foreach ($node in $xml.SelectNodes('//node')) {
        $rid = $node.GetAttribute('resource-id')
        $desc = $node.GetAttribute('content-desc')
        $text = $node.GetAttribute('text')
        if ($rid -like '*:id/Lcd_Result' -or $desc -match '^(Result|결과)\b') {
            $displayText = if ($text) { $text } else { $desc }
            return ($displayText -replace '[^\d]', '')
        }
    }
    return ''
}

function Get-ClickableCenterByResourceSuffix([xml]$xml, [string[]]$suffixes) {
    foreach ($suffix in $suffixes) {
        foreach ($node in $xml.SelectNodes('//node')) {
            if ($node.GetAttribute('clickable') -ne 'true') { continue }
            $rid = $node.GetAttribute('resource-id')
            if ($rid -notlike "*:id/$suffix") { continue }
            $bounds = $node.GetAttribute('bounds')
            if ($bounds -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
                return [pscustomobject]@{
                    x = [int](([int]$matches[1] + [int]$matches[3]) / 2)
                    y = [int](([int]$matches[2] + [int]$matches[4]) / 2)
                    id = $rid
                }
            }
        }
    }
    return $null
}

function Get-ClickableCentersByResourceSuffix([xml]$xml, [hashtable]$suffixMap) {
    $centers = @{}
    foreach ($key in $suffixMap.Keys) {
        $center = Get-ClickableCenterByResourceSuffix $xml ([string[]]$suffixMap[$key])
        if ($center) { $centers[$key] = $center }
    }
    return $centers
}

function Set-SeedDisplayValue([string]$adb, [string]$serial, [string]$orientation, [string]$seedValue, [int]$density = 0) {
    if ([string]::IsNullOrWhiteSpace($seedValue)) { return $true }
    $targetDigits = ($seedValue -replace '[^\d]', '')
    if ([string]::IsNullOrWhiteSpace($targetDigits)) { return $true }

    $currentDigits = Get-DisplayDigits $adb $serial
    if ($currentDigits -eq $targetDigits) {
        Write-Host "      seed display already set: $(Format-SeedDisplayValue $targetDigits)"
        return $true
    }

    $xmlPath = Get-UiDump $adb $serial -Force
    if (-not $xmlPath -or -not (Test-Path -LiteralPath $xmlPath)) {
        Write-Host "      WARNING: seed display skipped; UI dump unavailable"
        return $false
    }
    try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch {
        Write-Host "      WARNING: seed display skipped; UI dump parse failed: $($_.Exception.Message)"
        return $false
    }

    $landscape = $orientation -eq 'landscape'
    $clearSuffixes = if ($landscape) { @('Key_Clear_Landscape', 'Key_Clear') } else { @('Key_Clear', 'Key_Clear_Landscape') }
    $suffixMap = @{ clear = $clearSuffixes }
    foreach ($digit in '0','1','2','3','4','5','6','7','8','9') {
        $key = "Key_$digit"
        $suffixMap[$digit] = if ($landscape) { @("${key}_Landscape", $key) } else { @($key, "${key}_Landscape") }
    }

    $centers = Get-ClickableCentersByResourceSuffix $xml $suffixMap
    $clearCenter = $centers['clear']
    if (-not $clearCenter) {
        Write-Host "      WARNING: seed display skipped; clear key not found"
        return $false
    }

    Write-Host "      seed display (uidump): AC -> $(Format-SeedDisplayValue $targetDigits)"
    try { & $adb -s $serial shell input tap $clearCenter.x $clearCenter.y *>$null } catch {}
    Start-Sleep -Milliseconds 350

    foreach ($digit in $targetDigits.ToCharArray()) {
        $center = $centers[[string]$digit]
        if (-not $center) {
            Write-Host "      WARNING: seed display failed; key $digit not found"
            return $false
        }
        try { & $adb -s $serial shell input tap $center.x $center.y *>$null } catch {}
        Start-Sleep -Milliseconds 160
    }

    Start-Sleep -Milliseconds 500
    $verifiedDigits = Get-DisplayDigits $adb $serial
    if ($verifiedDigits -ne $targetDigits) {
        Write-Host "      WARNING: seed display verification failed; expected $targetDigits, got $verifiedDigits"
        return $false
    }
    Write-Host "      seed display verified: $(Format-SeedDisplayValue $targetDigits)"
    return $true
}

function Get-MemoryIndicatorText([string]$adb, [string]$serial) {
    # Lcd_MemoryIndicator는 HasMemoryRegister일 때만 트리에 보인다. 텍스트는 "M=999,999,999" 형태.
    $xmlPath = Get-UiDump $adb $serial -Force
    if (-not $xmlPath -or -not (Test-Path -LiteralPath $xmlPath)) { return '' }
    try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch { return '' }
    foreach ($node in $xml.SelectNodes('//node')) {
        $rid = $node.GetAttribute('resource-id')
        if ($rid -like '*:id/Lcd_MemoryIndicator') {
            $t = $node.GetAttribute('text')
            if (-not $t) { $t = $node.GetAttribute('content-desc') }
            return $t
        }
    }
    return ''
}

function Set-MemoryHistoryStress([string]$adb, [string]$serial, [string]$orientation) {
    # 메모리 표시(M=-999,999,999)와 미니 히스토리 3줄을 "최대 길이"로 가득 채운 스트레스 상태를 만든다.
    # 목적: MAX 길이 M= 값이 MAX 길이 미니 히스토리와 겹치는지 portrait에서 검증할 시드.
    # MAX 근거:
    #   - M=: FormatMemoryIndicatorValue는 포맷 결과 12자 초과 시 7유효숫자로 축약(짧아짐)하므로
    #     12자 포맷이 표시 한계. 999999999 M- => "-999,999,999"(정확히 12자) => "M=-999,999,999"(14자 최장).
    #   - 미니 히스토리: HistoryPreviewFormatter가 "{expr} = {result}"를 행당 35자로 wrap하므로
    #     wrap 없는 단일 행 최장은 35자. 미니 히스토리의 결과 표시는 콤마 포함이므로(실측: 15,555,555,554)
    #     9자리 덧셈이 정확히 35자를 채운다: "999999999+999999999 = 1,999,999,998" = 19+3+13 = 35자.
    #     10자리 덧셈은 38자 → 2행 wrap되어 한 항목이 행 예산을 소모하므로 쓰지 않는다(2026-06-11 실측).
    # 멱등: 메모리가 이미 설정돼 있으면(Lcd_MemoryIndicator 텍스트에 숫자 존재) 건너뛴다.
    # 메모리/히스토리는 AC로 지워지지 않으므로(엔진 Clear는 currentExpression만 비움),
    # 첫 portrait basic 캡처에서 한 번만 만들면 이후 모든 방향/모드 캡처에 지속된다.
    # 따라서 실제 시드 입력은 표준 키가 안정적인 첫(portrait basic) 캡처에서만 동작하도록 의도한다.
    $existing = Get-MemoryIndicatorText $adb $serial
    if ($existing -match '\d') {
        Write-Host "      memory/history stress already set: $existing"
        return $true
    }

    $xmlPath = Get-UiDump $adb $serial -Force
    if (-not $xmlPath -or -not (Test-Path -LiteralPath $xmlPath)) {
        Write-Host "      WARNING: memory/history stress skipped; UI dump unavailable"
        return $false
    }
    try { [xml]$xml = Get-Content $xmlPath -Raw -Encoding UTF8 } catch {
        Write-Host "      WARNING: memory/history stress skipped; UI dump parse failed: $($_.Exception.Message)"
        return $false
    }

    $landscape = $orientation -eq 'landscape'
    $suffixMap = @{}
    foreach ($digit in '0','1','2','3','4','5','6','7','8','9') {
        $key = "Key_$digit"
        $suffixMap[$digit] = if ($landscape) { @("${key}_Landscape", $key) } else { @($key, "${key}_Landscape") }
    }
    $suffixMap['clear']  = if ($landscape) { @('Key_Clear_Landscape', 'Key_Clear') } else { @('Key_Clear', 'Key_Clear_Landscape') }
    $suffixMap['plus']   = if ($landscape) { @('Key_Plus_Landscape', 'Key_Plus_BasicLandscape', 'Key_Plus_SciLandscape', 'Key_Plus') } else { @('Key_Plus', 'Key_Plus_Landscape', 'Key_Plus_BasicLandscape') }
    $suffixMap['equals'] = if ($landscape) { @('Key_Equals_Landscape', 'Key_Equals_BasicLandscape', 'Key_Equals_SciLandscape', 'Key_Equals') } else { @('Key_Equals', 'Key_Equals_Landscape', 'Key_Equals_BasicLandscape') }
    $suffixMap['msub']   = if ($landscape) { @('Key_MSub_TopScientificLandscape', 'Key_MSub_Landscape', 'Key_MSub_BasicLandscape', 'Key_MSub') } else { @('Key_MSub', 'Key_MSub_TopScientificLandscape', 'Key_MSub_Landscape', 'Key_MSub_BasicLandscape') }

    $centers = Get-ClickableCentersByResourceSuffix $xml $suffixMap
    $required = @('clear','plus','equals','msub','9','8','7','6','5','4','3','2','1','0')
    foreach ($r in $required) {
        if (-not $centers[$r]) {
            Write-Host "      WARNING: memory/history stress skipped; key '$r' not found (orientation=$orientation)"
            return $false
        }
    }

    $tap = {
        param($c)
        try { & $adb -s $serial shell input tap $c.x $c.y *>$null } catch {}
        Start-Sleep -Milliseconds 140
    }

    Write-Host "      memory/history stress: 3 max-length mini-history lines + M=-999,999,999"
    # 미니 히스토리 3줄 — 각 "expr = result"가 정확히 35자(= wrap 없는 단일 행 최장)인 9자리 덧셈.
    # 예: "999999999+999999999 = 1,999,999,998" = 19+3+13 = 35자(결과 콤마 포함).
    $calcs = @('999999999+999999999', '888888888+888888888', '777777777+777777777')
    foreach ($calc in $calcs) {
        & $tap $centers['clear']
        $parts = $calc.Split('+')
        foreach ($d in $parts[0].ToCharArray()) { & $tap $centers[[string]$d] }
        & $tap $centers['plus']
        foreach ($d in $parts[1].ToCharArray()) { & $tap $centers[[string]$d] }
        & $tap $centers['equals']
        Start-Sleep -Milliseconds 250
    }

    # 메모리: AC -> 999999999 -> M-  => M=-999,999,999 (14자 = 표시 가능 최장; M+보다 1자 김)
    & $tap $centers['clear']
    foreach ($d in '999999999'.ToCharArray()) { & $tap $centers[[string]$d] }
    & $tap $centers['msub']
    Start-Sleep -Milliseconds 350

    $verify = Get-MemoryIndicatorText $adb $serial
    if ($verify -notmatch '\d') {
        Write-Host "      WARNING: memory/history stress verification failed; memory indicator empty"
        return $false
    }
    Write-Host "      memory/history stress set: $verify"
    return $true
}

function Dismiss-Coachmark([string]$adb, [string]$serial) {
    # Coachmark "Got it" button bottom-right of welcome dialog.
    & $adb -s $serial shell input tap 540 1500 2>$null | Out-Null
    Start-Sleep -Milliseconds 500
    & $adb -s $serial shell input tap 800 1500 2>$null | Out-Null
}

function Force-Rotation([string]$adb, [string]$serial, [int]$rotation) {
    # rotation 0 = portrait, 1 = landscape
    & $adb -s $serial shell settings put system accelerometer_rotation 0 2>$null | Out-Null
    & $adb -s $serial shell settings put system user_rotation $rotation 2>$null | Out-Null
    Start-Sleep -Seconds 3
}

function Enable-ThreeButtonNavigation([string]$adb, [string]$serial) {
    # Match Deploy-AndCapture's emulator baseline so matrix captures use the same
    # navigation/inset model as interactive emulator checks and Galaxy comparison runs.
    & $adb -s $serial shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.threebutton 2>$null | Out-Null
    & $adb -s $serial shell cmd overlay enable com.android.internal.systemui.navbar.threebutton 2>$null | Out-Null
    & $adb -s $serial shell settings put secure navigation_mode 0 2>$null | Out-Null
    Start-Sleep -Seconds 2
}

function Parse-Bounds([string]$boundsText) {
    if (-not $boundsText) { return $null }
    if ($boundsText -match '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') {
        return [pscustomobject]@{
            Left   = [int]$matches[1]
            Top    = [int]$matches[2]
            Right  = [int]$matches[3]
            Bottom = [int]$matches[4]
            Width  = [int]$matches[3] - [int]$matches[1]
            Height = [int]$matches[4] - [int]$matches[2]
        }
    }
    return $null
}

function Extract-Meta([string]$adb, [string]$serial, [string]$slug, [string]$orientation, [string]$evidenceDir, [int]$density) {
    $prevEAP = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $dumpPath = Join-Path $evidenceDir ("device-$slug-$orientation-uidump.xml")
        # Force fresh dump (post-capture state must reflect what was just captured) then copy
        # the cache file to the per-orientation evidence path for archival.
        $cachedPath = Get-UiDump $adb $serial -Force
        if ($cachedPath -and (Test-Path $cachedPath)) {
            try { Copy-Item -LiteralPath $cachedPath -Destination $dumpPath -Force } catch {}
        }
        if (-not (Test-Path $dumpPath)) { return $null }

        [xml]$xml = Get-Content $dumpPath -Raw -Encoding UTF8
        $nodes = $xml.SelectNodes('//node')

    # Locate the calculator-screen content. We look for known content-descs / resource-ids.
    # Display panel: descend from CalculatorShell; we don't have explicit resource-id but the result label
    # has content-desc "결과 0" or similar. We use the bounds of the LCD region by finding the toolbar buttons
    # (e.g., "Open history") and assuming everything above is the display panel.
    $resultBounds = $null
    $historyBtnBounds = $null
    $key5Bounds = $null
    $keyEqualsBounds = $null
    $welcomePresent = $false
    $anrPresent = $false

    foreach ($n in $nodes) {
        $desc = $n.GetAttribute('content-desc')
        $text = $n.GetAttribute('text')
        $rid = $n.GetAttribute('resource-id')
        $b = $n.GetAttribute('bounds')
        if ($rid -like '*:id/Lcd_Result' -or $desc -match '^(Result|결과)\b') { $resultBounds = Parse-Bounds $b }
        elseif ($desc -match 'Open history') { $historyBtnBounds = Parse-Bounds $b }
        elseif ($desc -match '^(Five|Five key|Five )$') { $key5Bounds = Parse-Bounds $b }
        elseif ($desc -match 'equal|Equals|=' -or $text -eq '=') {
            if (-not $keyEqualsBounds) { $keyEqualsBounds = Parse-Bounds $b }
        }
        # welcome 코치마크 감지: 영어 'Welcome' + 한국어 '환영' + locale 무관 resource-id (ko-KR 회귀 방지).
        if ($text -match 'Welcome' -or $desc -match 'Welcome' -or $text -match '환영' -or $rid -like '*:id/CoachmarkOverlay') { $welcomePresent = $true }
        if ($text -match 'Application Not Responding' -or $text -match "isn't responding") { $anrPresent = $true }
    }

    # Convert pixel measurements to dp using density.
    $pxToDp = { param($v) if ($null -eq $v -or $density -le 0) { $null } else { [math]::Round($v * 160.0 / $density, 1) } }

    $meta = [ordered]@{
        slug             = $slug
        orientation      = $orientation
        density          = $density
        anrPresent       = $anrPresent
        welcomePresent   = $welcomePresent
        resultBoundsPx   = $resultBounds
        historyBtnBoundsPx = $historyBtnBounds
        key5BoundsPx     = $key5Bounds
        keyEqualsBoundsPx = $keyEqualsBounds
    }
    if ($historyBtnBounds) {
        $displayPanelHeightPx = $historyBtnBounds.Top
        $meta['displayPanelHeightPx'] = $displayPanelHeightPx
        $meta['displayPanelHeightDp'] = (& $pxToDp $displayPanelHeightPx)
    }
    if ($key5Bounds) {
        $meta['key5HeightPx'] = $key5Bounds.Height
        $meta['key5HeightDp'] = (& $pxToDp $key5Bounds.Height)
    }
    if ($keyEqualsBounds) {
        $meta['keyEqualsBottomPx'] = $keyEqualsBounds.Bottom
    }

        $metaPath = Join-Path $evidenceDir ("device-$slug-$orientation.meta.json")
        $meta | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $metaPath -Encoding UTF8
        return [pscustomobject]$meta
    }
    finally {
        $ErrorActionPreference = $prevEAP
    }
}

# ---- main ----

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $ManifestPath) { $ManifestPath = Join-Path $PSScriptRoot 'android-device-matrix.json' }
if (-not (Test-Path $ManifestPath)) { throw "Manifest not found: $ManifestPath" }

$AvdHome = Join-Path $RepoRoot '.android-device-matrix'
$env:ANDROID_AVD_HOME = $AvdHome
Write-Host "ANDROID_AVD_HOME = $AvdHome"

$SdkRoot = Find-SdkRoot
$Adb = Get-SdkTool $SdkRoot @('platform-tools\adb.exe')
$Emulator = Get-SdkTool $SdkRoot @('emulator\emulator.exe')
$DeployScript = Join-Path $PSScriptRoot 'Deploy-AndCapture.ps1'
if (-not $Adb -or -not $Emulator) { throw 'adb or emulator not found.' }
if (-not (Test-Path $DeployScript)) { throw "Deploy-AndCapture.ps1 missing at $DeployScript." }
Write-Host "adb       = $Adb"
Write-Host "emulator  = $Emulator"
if ($FastMatrix) {
    Write-Host "mode      = FastMatrix (install current APK, full-state capture, reuse matching running AVD when safe)"
}
if (-not $DryRun -and -not $FastMatrix) {
    Stop-MatrixOwnedEmulatorProcesses 'matrix-preflight-raw' | Out-Null
    Stop-ConnectedEmulatorsForMatrix $Adb 'matrix-preflight'
}

if (-not $Apk) {
    $Apk = Join-Path $RepoRoot 'src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.silverbell.retroscicalc-Signed.apk'
}
if (-not (Test-Path $Apk)) {
    throw "APK not found at $Apk. Build first: dotnet publish ... -p:EmbedAssembliesIntoApk=true -p:RuntimeIdentifier=android-x64 -p:AndroidPackageFormat=apk -c Debug"
}
$ApkHash = Get-FileSha256 $Apk
Write-Host "apk       = $Apk"
Write-Host "apkHash   = $ApkHash"
if ([string]::IsNullOrWhiteSpace($SeedDisplayValue)) {
    Write-Host "display   = seed disabled"
} else {
    Write-Host "display   = $(Format-SeedDisplayValue $SeedDisplayValue) (seed from $SeedDisplayValue)"
}
if ($StressMemoryHistory) {
    Write-Host "stress    = memory+miniHistory (max-length M=-999,999,999 + 3x 35-char mini-history lines, portrait overlap check)"
}

$manifest = Get-Content $ManifestPath -Raw | ConvertFrom-Json
if ($Slugs -and $Slugs.Count -gt 0) {
    # Accept either "-Slugs a,b,c" (single comma-joined string from bash) or a real array.
    $slugSet = @($Slugs | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $manifest = @($manifest | Where-Object { $slugSet -contains $_.slug })
    Write-Host "Slug filter: $($slugSet -join ', ')  -> $($manifest.Count) entries"
}

if ($IncludeBaseline) {
    Write-Warning "-IncludeBaseline is a legacy no-op for this script. Matrix captures S22 current-code evidence only and never overwrites the protected baseline folder."
}

function Get-DeviceSupportPolicy([string]$Slug) {
    $unsupportedCaptures = New-Object System.Collections.Generic.List[string]
    $notes = New-Object System.Collections.Generic.List[string]
    $runDevice = $true

    switch ($Slug) {
        'zflip6_cover_square' {
            $runDevice = $false
            foreach ($capture in @('portraitBasic', 'portraitSci', 'landscapeBasic', 'landscapeSci')) {
                $unsupportedCaptures.Add($capture)
            }
            $notes.Add('unsupported_by_policy: Z Flip cover screen is not a supported app target; skipped without launch.')
            break
        }
        { $_ -in @('zfold7_outer_narrow', 'zfold7_inner_split') } {
            foreach ($capture in @('landscapeBasic', 'landscapeSci')) {
                $unsupportedCaptures.Add($capture)
            }
            $notes.Add('unsupported_by_policy: Z Fold landscape captures are intentionally skipped; portrait calculator-only is the supported target.')
            break
        }
    }

    [pscustomobject]@{
        runDevice = $runDevice
        unsupportedCaptures = @($unsupportedCaptures)
        notes = @($notes)
    }
}

$today = Get-Date -Format 'yyyy-MM-dd'
$evidenceDir = Join-Path $RepoRoot ("docs\quality\ui-evidence\$today")
if (-not (Test-Path $evidenceDir)) { New-Item -ItemType Directory -Path $evidenceDir | Out-Null }
$runlogPath = Join-Path $evidenceDir 'android-device-matrix-runlog.json'
Write-Host "evidence  = $evidenceDir"
Write-Host ''

$runStart = Get-Date
$results = New-Object System.Collections.Generic.List[object]

foreach ($entry in $manifest) {
    $slug = $entry.slug
    $avd = $entry.avdName
    $supportPolicy = Get-DeviceSupportPolicy $slug
    $row = [ordered]@{
        slug        = $slug
        avdName     = $avd
        label       = $entry.label
        supportPolicy = [ordered]@{
            runDevice = $supportPolicy.runDevice
            unsupportedCaptures = @($supportPolicy.unsupportedCaptures)
        }
        unsupportedCaptures = @($supportPolicy.unsupportedCaptures)
        startTime   = (Get-Date).ToString('o')
        status      = 'started'
        portraitBasic = $null
        portraitSci   = $null
        landscapeBasic = $null
        landscapeSci   = $null
        portraitBasicMeta  = $null
        portraitSciMeta    = $null
        landscapeBasicMeta = $null
        landscapeSciMeta   = $null
        bootSeconds = $null
        captureSeconds = $null
        totalSeconds = $null
        dumpCalls   = $null
        matrixMode  = if ($FastMatrix) { 'FastMatrix' } else { 'ColdMatrix' }
        apkHash     = $ApkHash
        installSkipped = $false
        reusedAvd   = $false
        keptAlive   = $false
        timings     = [ordered]@{}
        bootHeartbeats = @()
        bootRecoveryActions = @()
        notes       = @()
    }
    foreach ($note in @($supportPolicy.notes)) {
        $row.notes = @($row.notes + $note)
    }

    $modelStart = Get-Date
    Write-Host "==> $slug ($avd)"

    if ($DryRun) {
        if (-not $supportPolicy.runDevice) {
            Write-Host '    DryRun: unsupported_by_policy; would skip boot/install/launch/capture.'
        } elseif (@($supportPolicy.unsupportedCaptures).Count -gt 0) {
            Write-Host "    DryRun: would boot and capture supported slots only; unsupported=$($supportPolicy.unsupportedCaptures -join ',')."
        } else {
            if ($FastMatrix -and @($manifest).Count -eq 1) {
                Write-Host '    DryRun: would boot/reuse, capture portrait+landscape, keep alive after success.'
            } else {
                Write-Host '    DryRun: would boot, capture portrait+landscape, kill.'
            }
        }
        $row.status = 'dryrun'
        $results.Add([pscustomobject]$row)
        continue
    }

    if (-not $supportPolicy.runDevice) {
        Write-Host '    unsupported_by_policy: skipping boot/install/launch/capture.'
        $row.status = 'unsupported_by_policy'
        $row.totalSeconds = 0
        $results.Add([pscustomobject]$row)
        continue
    }

    try {
        $singleSlugFastMatrix = $FastMatrix -and (@($manifest).Count -eq 1)
        if ($FastMatrix -and -not $singleSlugFastMatrix) {
            $row.notes = @($row.notes + 'fast_matrix_multi_slug_keepalive_disabled: sequential safety mode avoids leaving many AVDs running')
        }

        if ($FastMatrix) {
            $reuseStart = Start-TimingStage $row.timings 'reuseAvdProbe'
            $serial = Find-RunningAvdSerial $Adb $avd
            Stop-TimingStage $row.timings 'reuseAvdProbe' $reuseStart
            if ($serial) {
                $row.reusedAvd = $true
                $row.bootSeconds = 0
                $row.timings['bootSkipped'] = $true
                Write-Host "    reusing running AVD $avd at $serial"
            }
        }

        if (-not $serial) {
            if (-not $FastMatrix -or -not $singleSlugFastMatrix) {
                $rawBefore = Stop-MatrixOwnedEmulatorProcesses "raw-before-boot-$slug"
                if (@($rawBefore).Count -gt 0) {
                    $row.bootRecoveryActions = @($row.bootRecoveryActions + [pscustomobject]@{
                        action = 'raw_process_cleanup_before_boot'
                        count = @($rawBefore).Count
                        processes = @($rawBefore)
                        timestamp = (Get-Date).ToString('o')
                    })
                }
                Stop-ConnectedEmulatorsForMatrix $Adb "before-boot-$slug"
            }

            # Boot target AVD. -skip-adb-auth bypasses the "Allow USB debugging?" dialog entirely.
            # Default is headless (-no-window) so the matrix does not pop GUI windows on the user's
            # desktop. Use -Headed to override (debugging only).
            $bootMode = if ($Headed) { 'headed' } else { 'headless' }
            Write-Host "    booting $avd (no-snapshot-load, skip-adb-auth, $bootMode)"
            $bootStart = Start-TimingStage $row.timings 'boot'
            $emuArgs = @('-avd', $avd, '-no-snapshot-load', '-no-boot-anim', '-skip-adb-auth')
            if (-not $Headed) { $emuArgs += '-no-window' }
            # baseline(S22 실기기, ko-KR)과 캡처 라벨을 일치시키기 위해 emulator 부팅부터 한국어로 시작.
            # -prop persist.sys.locale 은 emulator 시작 시 init이 받아들이므로 SELinux 권한 문제 없이 적용된다.
            # 부팅 후 settings put 만 호출하면 system_server에는 반영되지만 SystemUI/앱 등에는 즉시 반영 안 되는
            # 이슈가 있어, 시작 prop 방식을 채택했다 (확인: 2026-05-29).
            $emuArgs += @('-prop', 'persist.sys.locale=ko-KR', '-prop', 'persist.sys.language=ko', '-prop', 'persist.sys.country=KR')
            $emuProc = Start-Process -FilePath $Emulator -ArgumentList $emuArgs -PassThru
            # Wait until adb sees the target AVD. Each heartbeat is persisted to the runlog so
            # boot stalls can be separated into adb command timeout, offline transport, wrong AVD,
            # or qemu-alive-without-transport.
            $deadline = (Get-Date).AddMinutes(5)
            $offlineSeen = 0
            $adbTimeoutSeen = 0
            $bootProcessSeen = $false
            $bootProcessExited = $false
            while ((Get-Date) -lt $deadline) {
                Start-Sleep -Seconds 4
                $deviceState = Get-AdbDeviceRows $Adb 8
                $rawProcesses = @(Get-MatrixOwnedEmulatorProcesses)
                if ($rawProcesses.Count -gt 0) {
                    $bootProcessSeen = $true
                }
                $heartbeat = [ordered]@{
                    timestamp = (Get-Date).ToString('o')
                    elapsedSec = [math]::Round(((Get-Date) - $bootStart).TotalSeconds, 1)
                    adbDevicesTimedOut = [bool]$deviceState.timedOut
                    adbRows = @($deviceState.rows)
                    matrixProcessCount = $rawProcesses.Count
                    matrixProcesses = @($rawProcesses | Select-Object pid,name)
                }

                if ($bootProcessSeen -and $rawProcesses.Count -eq 0 -and -not $serial) {
                    $bootProcessExited = $true
                    $heartbeat.reason = 'emulator_process_exited_during_boot'
                    $row.bootRecoveryActions = @($row.bootRecoveryActions + [pscustomobject]@{
                        action = 'emulator_process_exited_during_boot'
                        elapsedSec = $heartbeat.elapsedSec
                        timestamp = (Get-Date).ToString('o')
                    })
                    $row.bootHeartbeats = @($row.bootHeartbeats + [pscustomobject]$heartbeat)
                    break
                }

                if ($deviceState.timedOut) {
                    $adbTimeoutSeen++
                    $heartbeat.reason = 'adb_devices_timeout'
                    if ($adbTimeoutSeen -eq 2) {
                        Write-Host '      adb devices timed out twice; reconnecting offline transports'
                        & $Adb reconnect offline 2>$null | Out-Null
                        $row.bootRecoveryActions = @($row.bootRecoveryActions + [pscustomobject]@{
                            action = 'adb_reconnect_offline_after_devices_timeout'
                            timestamp = (Get-Date).ToString('o')
                        })
                    }
                } else {
                    $rows = @($deviceState.rows)
                    if ($rows.Count -eq 0) {
                        $heartbeat.reason = 'no_emulator_transport'
                    }
                    foreach ($device in $rows) {
                        if ($device.state -eq 'offline') {
                            $offlineSeen++
                        }
                        if ($device.state -ne 'device') { continue }
                        $candidateAvd = Get-EmulatorAvdName $Adb $device.serial
                        $device | Add-Member -NotePropertyName avdNameProbe -NotePropertyValue $candidateAvd -Force
                        if ($candidateAvd -eq $avd) {
                            $serial = $device.serial
                            $heartbeat.reason = 'target_adb_online'
                            break
                        }
                    }
                    if (-not $heartbeat.reason -and $offlineSeen -gt 0) {
                        $heartbeat.reason = 'offline_transport_seen'
                    } elseif (-not $heartbeat.reason) {
                        $heartbeat.reason = 'wrong_or_unknown_emulator_transport'
                    }
                    if ($offlineSeen -eq 3) {
                        Write-Host '      offline emulator transport repeated; reconnecting offline transports'
                        & $Adb reconnect offline 2>$null | Out-Null
                        $row.bootRecoveryActions = @($row.bootRecoveryActions + [pscustomobject]@{
                            action = 'adb_reconnect_offline_after_repeated_offline'
                            timestamp = (Get-Date).ToString('o')
                        })
                    }
                }
                $row.bootHeartbeats = @($row.bootHeartbeats + [pscustomobject]$heartbeat)
                if ($serial) { break }
            }
            if (-not $serial) {
                $failureProcesses = @(Get-MatrixOwnedEmulatorProcesses)
                $row.bootRecoveryActions = @($row.bootRecoveryActions + [pscustomobject]@{
                    action = 'raw_process_inventory_on_boot_connect_failure'
                    count = $failureProcesses.Count
                    processes = @($failureProcesses)
                    timestamp = (Get-Date).ToString('o')
                })
                if ($bootProcessExited) {
                    throw "emulator $avd exited during boot before target ADB became stable."
                }
                throw "emulator $avd did not connect within 5 minutes."
            }
            Add-TimingInstant $row.timings 'adbOnline'
            Write-Host "    serial: $serial"

            $sysBootStart = Start-TimingStage $row.timings 'sysBootCompleted'
            if (-not (Wait-Boot $Adb $serial 300)) { throw 'sys.boot_completed did not reach 1 within 5 minutes.' }
            Stop-TimingStage $row.timings 'sysBootCompleted' $sysBootStart
            $settleStart = Start-TimingStage $row.timings 'smartPostBootSettle'
            $settleReady = Wait-PostBootSmartSettle -adb $Adb -serial $serial -MaxSeconds 22
            Stop-TimingStage $row.timings 'smartPostBootSettle' $settleStart
            if (-not $settleReady) {
                $row.notes = @($row.notes + 'smart_post_boot_settle_reached_cap')
            }
            $row.bootSeconds = [math]::Round(((Get-Date) - $bootStart).TotalSeconds, 1)
            Stop-TimingStage $row.timings 'boot' $bootStart
        }

        Write-Host '    enabling emulator 3-button navigation...'
        $navStart = Start-TimingStage $row.timings 'enableNavigation'
        Enable-ThreeButtonNavigation $Adb $serial
        Stop-TimingStage $row.timings 'enableNavigation' $navStart

        # System locale을 baseline(한글)과 같은 ko-KR로 통일.
        # 이렇게 하면 우리 앱이 한국어 리소스(`기록`, `메모`, `설정` 등)를 사용해 캡처가 baseline과
        # 라벨 일치한다. settings put system system_locales 만으로 충분하며,
        # setprop persist.sys.locale 은 SELinux 권한이 부족해 거부됨 — 우리에겐 필요 없음.
        # broadcast LOCALE_CHANGED 도 shell uid 권한 부족이라 호출하지 않는다.
        # 우리 앱은 다음 launch 시점에 system_locales 를 따라 한국어로 표시된다.
        Write-Host '    setting system locale to ko-KR...'
        $localeStart = Start-TimingStage $row.timings 'setLocale'
        $localeBefore = (& $Adb -s $serial shell "settings get system system_locales" 2>$null | Out-String).Trim()
        & $Adb -s $serial shell "settings put system system_locales ko-KR" 2>&1 | Out-Null
        $localeAfter = (& $Adb -s $serial shell "settings get system system_locales" 2>$null | Out-String).Trim()
        Stop-TimingStage $row.timings 'setLocale' $localeStart
        Write-Host "    locale: $localeBefore -> $localeAfter"
        if ($localeAfter -ne 'ko-KR') {
            Write-Host "    WARNING: locale 변경 실패 (expected ko-KR, got '$localeAfter'). 캡처는 진행하되 라벨이 영어로 나올 수 있음."
        }

        # Read dp size.
        $wmSize = ((& $Adb -s $serial shell wm size) -join '').Trim()
        $wmDensity = ((& $Adb -s $serial shell wm density) -join '').Trim()
        $row.wmSize = $wmSize
        $row.wmDensity = $wmDensity
        Write-Host "    $wmSize | $wmDensity"

        $densityMatch = if ($wmDensity -match '(\d+)\s*$') { [int]$matches[1] } else { 0 }

        # Wait for PackageManager to actually be ready — `sys.boot_completed=1` only signals init,
        # not that the package service is accepting installs. Without this, `adb install` races and
        # dies with "Failure calling service package: Broken pipe (32)" especially when the System UI
        # ANRs during the settle window.
        $pmStart = Start-TimingStage $row.timings 'packageManagerReady'
        $pmReady = $false
        for ($pmAttempt = 1; $pmAttempt -le 30 -and -not $pmReady; $pmAttempt++) {
            $pmCheck = (& $Adb -s $serial shell pm path android 2>&1 | Out-String).Trim()
            if ($pmCheck -match '^package:') { $pmReady = $true; break }
            Start-Sleep -Seconds 2
        }
        Stop-TimingStage $row.timings 'packageManagerReady' $pmStart
        if (-not $pmReady) {
            Write-Host "    WARNING: pm path android never returned a package after 60s; proceeding anyway"
        } else {
            Write-Host "    package manager ready"
        }

        # A3 from plan: confirm SurfaceFlinger (SystemUI render pipeline) is alive before install.
        # If render thread is wedged we'll hit System UI ANR mid-install. `dumpsys SurfaceFlinger`
        # is cheap (no uiautomator dump) and the presence of a "GLES" line means GPU init succeeded.
        $sfStart = Start-TimingStage $row.timings 'surfaceFlingerReady'
        $sfReady = $false
        for ($sfAttempt = 1; $sfAttempt -le 5 -and -not $sfReady; $sfAttempt++) {
            $sfOut = (& $Adb -s $serial shell dumpsys SurfaceFlinger 2>&1 | Out-String)
            if ($sfOut -match 'GLES:') { $sfReady = $true; break }
            Start-Sleep -Seconds 4
        }
        Stop-TimingStage $row.timings 'surfaceFlingerReady' $sfStart
        if ($sfReady) { Write-Host '    SurfaceFlinger ready' } else { Write-Host '    WARNING: SurfaceFlinger never reported GLES; proceeding with extra settle' ; Start-Sleep -Seconds 20 }
        Start-Sleep -Seconds 5

        # Pre-install ANR guard: if System UI has already ANR'd at this point, wait it out (no taps).
        $preInstallStableStart = Start-TimingStage $row.timings 'stablePostBootPreInstall'
        Handle-SystemUiAnr $Adb $serial | Out-Null
        Wait-SystemStable -adb $Adb -serial $serial -Phase 'post-boot/pre-install' -CleanSamples 3 -TimeoutSec 120 | Out-Null
        Stop-TimingStage $row.timings 'stablePostBootPreInstall' $preInstallStableStart

        # Install APK with retry on broken-pipe / package-service failures.
        $installStart = Start-TimingStage $row.timings 'install'
        $installSuccess = $false
        for ($installAttempt = 1; $installAttempt -le 3 -and -not $installSuccess; $installAttempt++) {
            $installOut = & $Adb -s $serial install --no-incremental -r $Apk 2>&1
            $installJoined = ($installOut | Out-String).Trim()
            if ($installJoined -match 'Success') {
                $installSuccess = $true
                break
            }
            Write-Host ("    install attempt {0} failed: {1}" -f $installAttempt, $installJoined)
            if ($installAttempt -lt 3) {
                # Broken pipe / package-service failure → System UI may have ANR'd. Wait it out first
                # (Handle-SystemUiAnr does a 30s settle), THEN re-poll PackageManager, then retry.
                Handle-SystemUiAnr $Adb $serial | Out-Null
                for ($recheck = 1; $recheck -le 15; $recheck++) {
                    $pmCheck = (& $Adb -s $serial shell pm path android 2>&1 | Out-String).Trim()
                    if ($pmCheck -match '^package:') { break }
                    Start-Sleep -Seconds 2
                }
            }
        }
        if (-not $installSuccess) {
            Write-Host "    install failed after 3 attempts: $installJoined"
            throw 'install failed'
        }
        Stop-TimingStage $row.timings 'install' $installStart
        Write-Host '    apk installed'

        # 우리 앱에만 ko-KR per-app locale 적용 (Android 13+ LocaleManager).
        # baseline은 한국어 라벨(`기록`/`메모`/`설정`)로 캡처돼 있는데 AVD system image는 `ro.product.locale=en-US`로 빌드돼
        # 시스템 UI를 한국어로 못 바꾼다. 다만 LocaleManager API로 앱 단위 locale을 강제하면 우리 앱만 한국어로 뜬다.
        # 확인 2026-05-29: cmd locale set-app-locales --user current ... 한 줄이면 다음 launch부터 한국어 라벨이 나온다.
        & $Adb -s $serial shell "cmd locale set-app-locales com.silverbell.retroscicalc --user current --locales ko-KR" 2>&1 | Out-Null
        $appLocale = (& $Adb -s $serial shell "cmd locale get-app-locales com.silverbell.retroscicalc --user current" 2>$null | Out-String).Trim()
        Write-Host "    app locale: $appLocale"

        $slugKebab = $slug.Replace('_','-')

        # Launch app — simple linear flow that mirrors what works manually.
        # Large/Fold-class AVDs frequently throw a "System UI isn't responding" ANR right after
        # launch, which steals focus back from our app. Tapping 'Wait' usually clears it but the
        # dialog can re-appear before our focus re-check. Loop more aggressively: per launch
        # attempt, poll focus up to 8 times, dismissing any ANR between polls and waiting longer
        # each iteration so the System UI thread can settle.
        $captureStart = Get-Date
        $launchStart = Start-TimingStage $row.timings 'launch'
        $launchOk = $false
        & $Adb -s $serial logcat -c 2>$null | Out-Null
        for ($attempt = 1; $attempt -le 3 -and -not $launchOk; $attempt++) {
            & $Adb -s $serial shell am force-stop com.silverbell.retroscicalc 2>$null | Out-Null
            Start-Sleep -Seconds 2
            # Pre-empt any lingering System UI ANR before re-launching (30s settle, no immediate tap).
            Handle-SystemUiAnr $Adb $serial | Out-Null
            $launch = & $Adb -s $serial shell am start -W -n 'com.silverbell.retroscicalc/crc641f84ad03e3d4c730.MainActivity' 2>&1
            $launchSummary = (($launch | Select-String 'Status|TotalTime|WaitTime') -join ' ')
            Write-Host ("    launch attempt {0}: {1}" -f $attempt, $launchSummary)

            $focusOnApp = $false
            for ($poll = 1; $poll -le 8 -and -not $focusOnApp; $poll++) {
                Start-Sleep -Seconds 5
                $focusText = Get-Focus $Adb $serial
                if ($focusText -match 'com\.silverbell\.retroscicalc') {
                    Write-Host ("    focus on app (poll {0}): {1}" -f $poll, $focusText)
                    $focusOnApp = $true
                    break
                }
                Write-Host ("    poll {0} focus: {1}" -f $poll, $focusText)
                if ($focusText -match 'Application Not Responding|systemui') {
                    # System UI ANR — wait 30s for SystemUI to recover before tapping (A2 guard).
                    Handle-SystemUiAnr $Adb $serial | Out-Null
                    # Re-foreground our app once the ANR clears.
                    & $Adb -s $serial shell am start -n 'com.silverbell.retroscicalc/crc641f84ad03e3d4c730.MainActivity' 2>$null | Out-Null
                } elseif ($focusText -match 'launcher\.NexusLauncher') {
                    # Launcher came up — just re-foreground the app, no need to dump UI.
                    & $Adb -s $serial shell am start -n 'com.silverbell.retroscicalc/crc641f84ad03e3d4c730.MainActivity' 2>$null | Out-Null
                }
            }

            if ($focusOnApp) {
                # Dismiss welcome coachmark via uiautomator (cache-aware; only taps Got it / Allow etc).
                Dismiss-SystemDialogs $Adb $serial
                Start-Sleep -Seconds 2
                $focusText2 = Get-Focus $Adb $serial
                if ($focusText2 -match 'com\.silverbell\.retroscicalc') {
                    $launchOk = $true
                    break
                }
                Write-Host "    focus lost after dismiss: $focusText2"
            }
            Start-Sleep -Seconds 3
        }
        if (-not $launchOk) {
            $launchLogPath = Join-Path $evidenceDir ("device-{0}-launch-failure-logcat.txt" -f $slugKebab)
            & $Adb -s $serial logcat -d -t 300 AndroidRuntime:E mono-rt:E DOTNET:E monodroid:E ActivityTaskManager:I ActivityManager:I *:S 2>$null |
                Set-Content -LiteralPath $launchLogPath -Encoding UTF8
            $row.notes = @($row.notes + "launch_failure_logcat: $launchLogPath")
            throw 'app did not gain focus after 3 attempts.'
        }
        Stop-TimingStage $row.timings 'launch' $launchStart
        $preCaptureStableStart = Start-TimingStage $row.timings 'stablePostLaunchPreCaptureSequence'
        Wait-SystemStable -adb $Adb -serial $serial -Phase 'post-launch/pre-capture-sequence' -RequireAppFocus -CleanSamples 3 -TimeoutSec 120 | Out-Null
        Stop-TimingStage $row.timings 'stablePostLaunchPreCaptureSequence' $preCaptureStableStart

        # Label uses kebab-case (Deploy-AndCapture enforces lower/digits/dash only).
        $labelBasic = "device-$slugKebab-basic"
        $labelSci   = "device-$slugKebab-sci"

        # Helper: invoke Deploy-AndCapture without letting its adb-pull stderr propagate as fatal here.
        $invokeCapture = {
            param($script, $label, $orientation)
            $prev = $ErrorActionPreference
            $ErrorActionPreference = 'Continue'
            $captureTimingName = ("capture_{0}_{1}" -f ($label -replace '[^A-Za-z0-9]+','_'), $orientation)
            $captureStageStart = Start-TimingStage $row.timings $captureTimingName
            try {
                $captureStableStart = Start-TimingStage $row.timings "${captureTimingName}_stable"
                Handle-SystemUiAnr $Adb $serial | Out-Null
                # 게이트 boolean은 마지막 출력값을 $true와 엄격 비교한다. 2026-06-11 전체 run에서
                # 이 게이트들이 우회되어 시드 없는 캡처가 status=ok로 남는 사고가 있었다.
                # 출력 오염(다중 출력)·비boolean 반환이 섞여도 [-1] -ne $true 비교는 안전하다.
                $stableForCapture = @(Wait-SystemStable -adb $Adb -serial $serial -Phase "pre-capture/$label" -RequireAppFocus -CleanSamples 3 -TimeoutSec 120)[-1]
                if ($stableForCapture -ne $true) {
                    throw "stability gate failed before capture: $label/$orientation"
                }
                Stop-TimingStage $row.timings "${captureTimingName}_stable" $captureStableStart
                $seedStart = Start-TimingStage $row.timings "${captureTimingName}_seed"
                if ($StressMemoryHistory) {
                    $stressOk = @(Set-MemoryHistoryStress $Adb $serial $orientation)[-1]
                    if ($stressOk -ne $true) {
                        $row.notes = @($row.notes + "memory_history_stress_failed: $label/$orientation")
                        throw "memory/history stress setup failed before capture: $label/$orientation"
                    }
                }
                $seedOk = @(Set-SeedDisplayValue $Adb $serial $orientation $SeedDisplayValue $densityMatch)[-1]
                if ($seedOk -ne $true) {
                    $row.notes = @($row.notes + "seed_display_failed: expected $(Format-SeedDisplayValue $SeedDisplayValue) before $label/$orientation")
                    throw "seed display setup failed before capture: $label/$orientation"
                }
                Stop-TimingStage $row.timings "${captureTimingName}_seed" $seedStart
                $pngStart = Start-TimingStage $row.timings "${captureTimingName}_png"
                & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Action capture -Target emulator -DeviceSerial $serial -Label $label *>&1 | Where-Object { $_ -match 'docs/quality|portrait|landscape|->' } | ForEach-Object { Write-Host "      $_" }
                Stop-TimingStage $row.timings "${captureTimingName}_png" $pngStart
                $focusAfterCapture = Get-Focus $Adb $serial
                if ($focusAfterCapture -match 'Application Not Responding') {
                    Write-Host "      ANR appeared during capture; waiting and recapturing $label"
                    $badCapture = Get-ChildItem $evidenceDir -Filter ("$label-*.png") -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
                    if ($badCapture) {
                        Write-Host "      deleting ANR-contaminated capture: $($badCapture.Name)"
                        Remove-Item -LiteralPath $badCapture.FullName -Force
                    }
                    if (Handle-SystemUiAnr $Adb $serial) {
                        $recaptureStableStart = Start-TimingStage $row.timings "${captureTimingName}_recaptureStable"
                        $stableForRecapture = @(Wait-SystemStable -adb $Adb -serial $serial -Phase "pre-recapture/$label" -RequireAppFocus -CleanSamples 3 -TimeoutSec 120)[-1]
                        if ($stableForRecapture -ne $true) {
                            throw "stability gate failed before recapture: $label/$orientation"
                        }
                        Stop-TimingStage $row.timings "${captureTimingName}_recaptureStable" $recaptureStableStart
                        $recaptureSeedStart = Start-TimingStage $row.timings "${captureTimingName}_recaptureSeed"
                        if ($StressMemoryHistory) {
                            $stressOkRetry = @(Set-MemoryHistoryStress $Adb $serial $orientation)[-1]
                            if ($stressOkRetry -ne $true) {
                                $row.notes = @($row.notes + "memory_history_stress_failed: recapture $label/$orientation")
                                throw "memory/history stress setup failed before recapture: $label/$orientation"
                            }
                        }
                        $seedOkRetry = @(Set-SeedDisplayValue $Adb $serial $orientation $SeedDisplayValue $densityMatch)[-1]
                        if ($seedOkRetry -ne $true) {
                            $row.notes = @($row.notes + "seed_display_failed: expected $(Format-SeedDisplayValue $SeedDisplayValue) before recapture $label/$orientation")
                            throw "seed display setup failed before recapture: $label/$orientation"
                        }
                        Stop-TimingStage $row.timings "${captureTimingName}_recaptureSeed" $recaptureSeedStart
                        $recapturePngStart = Start-TimingStage $row.timings "${captureTimingName}_recapturePng"
                        & powershell -NoProfile -ExecutionPolicy Bypass -File $script -Action capture -Target emulator -DeviceSerial $serial -Label $label *>&1 | Where-Object { $_ -match 'docs/quality|portrait|landscape|->' } | ForEach-Object { Write-Host "      $_" }
                        Stop-TimingStage $row.timings "${captureTimingName}_recapturePng" $recapturePngStart
                        $focusAfterRetry = Get-Focus $Adb $serial
                        if ($focusAfterRetry -match 'Application Not Responding') {
                            $retryCapture = Get-ChildItem $evidenceDir -Filter ("$label-*.png") -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
                            if ($retryCapture) {
                                Write-Host "      deleting retry capture because ANR is still present: $($retryCapture.Name)"
                                Remove-Item -LiteralPath $retryCapture.FullName -Force
                            }
                            throw "ANR still present after recapture for $label"
                        }
                    }
                }
                # 캡처 후 스트레스 상태 하드 검증: 게이트가 우회되더라도 M= 없는 PNG가
                # status=ok 증거로 남지 못하게 캡처 직후 실제 디바이스 상태를 다시 읽는다(2026-06-11 사고 재발 방지).
                if ($StressMemoryHistory) {
                    $memAfterCapture = @(Get-MemoryIndicatorText $Adb $serial)[-1]
                    if ($memAfterCapture -notmatch '^M=') {
                        $row.notes = @($row.notes + "stress_state_missing_after_capture: $label/$orientation")
                        throw "stress state missing after capture: $label/$orientation (memory indicator: '$memAfterCapture')"
                    }
                }
            }
            finally {
                Stop-TimingStage $row.timings $captureTimingName $captureStageStart
                $ErrorActionPreference = $prev
            }
        }

        # Helper: locate the just-written capture by label and orientation suffix.
        $findCapture = {
            param($prefix, $orientation)
            $hit = (Get-ChildItem $evidenceDir -Filter ("$prefix-*-$orientation.png") -ErrorAction SilentlyContinue | Where-Object { $_.Name -notmatch '-scale\.png$' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1)
            if (-not $hit) {
                $hit = (Get-ChildItem $evidenceDir -Filter ("$prefix-*-current.png") -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1)
            }
            if (-not $hit) {
                $hit = (Get-ChildItem $evidenceDir -Filter ("$prefix-$orientation-*.png") -ErrorAction SilentlyContinue | Where-Object { $_.Name -notmatch '-scale\.png$' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1)
            }
            return $hit
        }

        $normalizeCaptureName = {
            param($file, $slugPart, $orientation)
            if (-not $file) { return $null }
            $timestamp = $null
            if ($file.Name -match 'device-[^-]+(?:-[^-]+)*-(?:basic|sci)-(\d{6})-(?:current|portrait|landscape)\.png$') {
                $timestamp = $matches[1]
            } elseif ($file.Name -match 'device-[^-]+(?:-[^-]+)*-(?:basic|sci)-(?:portrait|landscape)-(\d{6})\.png$') {
                $timestamp = $matches[1]
            } else {
                $timestamp = Get-Date -Format 'HHmmss'
            }

            $target = Join-Path $evidenceDir ("device-{0}-{1}-{2}.png" -f $slugPart, $orientation, $timestamp)
            if ($file.FullName -ne $target) {
                Move-Item -LiteralPath $file.FullName -Destination $target -Force
            }

            return Get-Item -LiteralPath $target
        }

        $invokeMeta = {
            param($slotName, $slugPart, $orientation)
            $metaTimingName = ("meta_{0}_{1}" -f ($slotName -replace '[^A-Za-z0-9]+','_'), $orientation)
            $metaStart = Start-TimingStage $row.timings $metaTimingName
            try {
                return Extract-Meta $Adb $serial $slugPart $orientation $evidenceDir $densityMatch
            }
            finally {
                Stop-TimingStage $row.timings $metaTimingName $metaStart
            }
        }

        $unsupportedCaptures = @($row.unsupportedCaptures)
        $portraitSupported = -not ($unsupportedCaptures -contains 'portraitBasic' -or $unsupportedCaptures -contains 'portraitSci')
        $landscapeSupported = -not ($unsupportedCaptures -contains 'landscapeBasic' -or $unsupportedCaptures -contains 'landscapeSci')

        if ($portraitSupported) {
            # Capture sequence: portrait basic -> portrait SCI+. If landscape is supported,
            # continue with landscape SCI+ -> landscape basic. Unsupported directions are not
            # captured and are reported as policy N/A, never as missing files.
            Write-Host '    capturing portrait (Basic)...'
            Force-Rotation $Adb $serial 0
            Start-Sleep -Seconds 3
            & $invokeCapture $DeployScript $labelBasic 'portrait'
            $hit = & $findCapture $labelBasic 'portrait'
            $hit = & $normalizeCaptureName $hit "$slugKebab-basic" 'portrait'
            if ($hit) { $row.portraitBasic = $hit.FullName }
            try { $row.portraitBasicMeta = & $invokeMeta 'portraitBasic' "$slugKebab-basic" 'portrait' } catch { Write-Host "    portrait-basic meta extract warning: $_" }

            Write-Host '    toggling SCI on...'
            if (-not (Tap-SciToggle $Adb $serial)) { Write-Host "    WARNING: SCI toggle button not found in portrait" }
            Start-Sleep -Seconds 2
            Write-Host '    capturing portrait (SCI+)...'
            & $invokeCapture $DeployScript $labelSci 'portrait'
            $hit = & $findCapture $labelSci 'portrait'
            $hit = & $normalizeCaptureName $hit "$slugKebab-sci" 'portrait'
            if ($hit) { $row.portraitSci = $hit.FullName }
            try { $row.portraitSciMeta = & $invokeMeta 'portraitSci' "$slugKebab-sci" 'portrait' } catch { Write-Host "    portrait-sci meta extract warning: $_" }

            if ($landscapeSupported) {
                Write-Host '    capturing landscape (SCI+)...'
                Force-Rotation $Adb $serial 1
                Start-Sleep -Seconds 4
                & $invokeCapture $DeployScript $labelSci 'landscape'
                $hit = & $findCapture $labelSci 'landscape'
                $hit = & $normalizeCaptureName $hit "$slugKebab-sci" 'landscape'
                if ($hit) { $row.landscapeSci = $hit.FullName }
                try { $row.landscapeSciMeta = & $invokeMeta 'landscapeSci' "$slugKebab-sci" 'landscape' } catch { Write-Host "    landscape-sci meta extract warning: $_" }

                Write-Host '    toggling SCI off...'
                if (-not (Tap-SciToggle $Adb $serial)) { Write-Host "    WARNING: SCI toggle button not found in landscape" }
                Start-Sleep -Seconds 2
                Write-Host '    capturing landscape (Basic)...'
                & $invokeCapture $DeployScript $labelBasic 'landscape'
                $hit = & $findCapture $labelBasic 'landscape'
                $hit = & $normalizeCaptureName $hit "$slugKebab-basic" 'landscape'
                if ($hit) { $row.landscapeBasic = $hit.FullName }
                try { $row.landscapeBasicMeta = & $invokeMeta 'landscapeBasic' "$slugKebab-basic" 'landscape' } catch { Write-Host "    landscape-basic meta extract warning: $_" }
            } else {
                Write-Host "    skipping landscape captures (unsupported_by_policy): $($unsupportedCaptures -join ',')"
            }
        } else {
            Write-Host "    skipping portrait captures (unsupported_by_policy): $($unsupportedCaptures -join ',')"
            Write-Host '    rotating to supported landscape before first capture...'
            Force-Rotation $Adb $serial 1
            Start-Sleep -Seconds 4

            Write-Host '    capturing landscape (Basic)...'
            & $invokeCapture $DeployScript $labelBasic 'landscape'
            $hit = & $findCapture $labelBasic 'landscape'
            $hit = & $normalizeCaptureName $hit "$slugKebab-basic" 'landscape'
            if ($hit) { $row.landscapeBasic = $hit.FullName }
            try { $row.landscapeBasicMeta = & $invokeMeta 'landscapeBasic' "$slugKebab-basic" 'landscape' } catch { Write-Host "    landscape-basic meta extract warning: $_" }

            Write-Host '    toggling SCI on...'
            if (-not (Tap-SciToggle $Adb $serial)) { Write-Host "    WARNING: SCI toggle button not found in landscape" }
            Start-Sleep -Seconds 2
            Write-Host '    capturing landscape (SCI+)...'
            & $invokeCapture $DeployScript $labelSci 'landscape'
            $hit = & $findCapture $labelSci 'landscape'
            $hit = & $normalizeCaptureName $hit "$slugKebab-sci" 'landscape'
            if ($hit) { $row.landscapeSci = $hit.FullName }
            try { $row.landscapeSciMeta = & $invokeMeta 'landscapeSci' "$slugKebab-sci" 'landscape' } catch { Write-Host "    landscape-sci meta extract warning: $_" }
        }

        # Restore portrait + auto rotation for next AVD cleanliness.
        Force-Rotation $Adb $serial 0
        & $Adb -s $serial shell settings put system accelerometer_rotation 1 2>$null | Out-Null

        $row.captureSeconds = [math]::Round(((Get-Date) - $captureStart).TotalSeconds, 1)
        $row.status = 'ok'
    }
    catch {
        Write-Host "    FAILED: $_"
        $row.status = 'failed'
        $row.notes += $_.ToString()
    }
    finally {
        # Record uiautomator dump count for this serial (diagnostic for plan's "<=7 dumps/AVD" goal).
        if ($serial -and $script:DumpCallCount.ContainsKey($serial)) {
            $row.dumpCalls = $script:DumpCallCount[$serial]
            Write-Host ("    uiautomator dump calls this AVD: {0}" -f $row.dumpCalls)
        }
        if ($serial) { Reset-UiDumpCache $serial }
        if ($FastMatrix -and $singleSlugFastMatrix -and $serial -and $row.status -eq 'ok') {
            Write-Host '    FastMatrix: keeping emulator alive for next same-slug run'
            $row.keptAlive = $true
            $row.timings['killSkipped'] = $true
        } else {
            # Kill emulator before next: try graceful adb emu kill, then process kill, then matrix-owned raw qemu cleanup.
            Write-Host '    killing emulator...'
            $killStart = Start-TimingStage $row.timings 'kill'
            try {
                $devRows = @((Get-AdbDeviceRows $Adb 8).rows | Where-Object { $_.state -in @('device', 'offline') })
                foreach ($device in $devRows) {
                    & $Adb -s $($device.serial) emu kill 2>$null | Out-Null
                }
            } catch {}
            Start-Sleep -Seconds 2
            if ($emuProc -and -not $emuProc.HasExited) {
                try { $emuProc.Kill() } catch {}
            }
            Stop-MatrixOwnedEmulatorProcesses "finally-$slug" | Out-Null
            Start-Sleep -Seconds 3
            Stop-TimingStage $row.timings 'kill' $killStart
        }
        $row.totalSeconds = [math]::Round(((Get-Date) - $modelStart).TotalSeconds, 1)
        if ($row.totalSeconds -ge 1800) {
            $row.notes = @($row.notes + "timing_sla_failed: model took $($row.totalSeconds)s (>= 1800s)")
        } elseif ($row.totalSeconds -ge 1200) {
            $row.notes = @($row.notes + "timing_warn_20min: model took $($row.totalSeconds)s")
        } elseif ($row.totalSeconds -ge 600) {
            $row.notes = @($row.notes + "timing_warn_10min: model took $($row.totalSeconds)s")
        }
        $results.Add([pscustomobject]$row)
        Write-Host "    done in $($row.totalSeconds)s (status=$($row.status))"
        Write-Host ''
        # Reset per-model vars.
        $serial = $null
        $emuProc = $null
    }
}

$runEnd = Get-Date
$totalMin = [math]::Round(($runEnd - $runStart).TotalMinutes, 1)

if ($DryRun) {
    Write-Host '==> Matrix dry run complete'
    Write-Host "    Total: $totalMin min"
    Write-Host "    Results: $($results.Count) entries"
    Write-Host '    No runlog/report/evidence files were written in DryRun mode.'
    $leafOrBlank = { param($path) if ($path) { Split-Path $path -Leaf } else { '' } }
    $results | ForEach-Object {
        "{0,-32} {1,-8} pB={2} pS={3} lB={4} lS={5}" -f $_.slug, $_.status,
            (& $leafOrBlank $_.portraitBasic), (& $leafOrBlank $_.portraitSci),
            (& $leafOrBlank $_.landscapeBasic), (& $leafOrBlank $_.landscapeSci)
    } | Write-Host
    return
}

$mergedResults = New-Object System.Collections.Generic.List[object]
if ($Slugs -and $Slugs.Count -gt 0 -and (Test-Path $runlogPath)) {
    try {
        $prior = Get-Content $runlogPath -Raw | ConvertFrom-Json
        $newSlugs = $results | ForEach-Object { $_.slug }
        foreach ($p in $prior.results) {
            if ($newSlugs -notcontains $p.slug) { $mergedResults.Add($p) }
        }
    } catch {}
}
foreach ($r in $results) { $mergedResults.Add($r) }

$runlog = [ordered]@{
    apk         = $Apk
    apkHash     = $ApkHash
    matrixMode  = if ($FastMatrix) { 'FastMatrix' } else { 'ColdMatrix' }
    seedDisplayValue = $SeedDisplayValue
    seedDisplayFormatted = (Format-SeedDisplayValue $SeedDisplayValue)
    stressMemoryHistory = [bool]$StressMemoryHistory
    runStart    = $runStart.ToString('o')
    runEnd      = $runEnd.ToString('o')
    totalMinutes = $totalMin
    avdHome     = $AvdHome
    results     = $mergedResults
}
$runlog | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $runlogPath -Encoding UTF8

$analysisScript = Join-Path $PSScriptRoot 'Analyze-AndroidDeviceMatrix.ps1'
if (Test-Path -LiteralPath $analysisScript) {
    try {
        # baseline-ratios.json 이 있으면 자동으로 같이 넘겨서 비율 편차 게이트 + baseline-scale PNG 생성을 한 번에.
        $analyzeArgs = @('-NoProfile', '-File', $analysisScript, '-EvidenceDir', $evidenceDir, '-RunlogPath', $runlogPath)
        $baselineRatiosJson = Join-Path $RepoRoot 'docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json'
        if (Test-Path -LiteralPath $baselineRatiosJson) {
            $analyzeArgs += @('-BaselineRatiosPath', $baselineRatiosJson)
        }
        & pwsh @analyzeArgs | Write-Host
    } catch {
        Write-Warning "Matrix numeric analysis failed: $($_.Exception.Message)"
    }
}

# --- Auto-generate android-device-matrix-report.md from runlog (SSOT 9.8 obligation) ---
function New-MatrixReport {
    param(
        [Parameter(Mandatory)] [object]$RunLog,
        [Parameter(Mandatory)] [string]$EvidenceDir,
        [Parameter(Mandatory)] [string]$ReportPath
    )

    $verdictForCapture = {
        param([object]$row, [string]$propertyName)
        if (@($row.unsupportedCaptures) -contains $propertyName) { return 'UNSUPPORTED' }
        $capPath = $row.$propertyName
        if (-not $capPath) { return 'MISSING' }
        if ([System.IO.Path]::IsPathRooted($capPath)) {
            $full = $capPath
        } else {
            $full = Join-Path $EvidenceDir ([System.IO.Path]::GetFileName($capPath))
        }
        if (Test-Path -LiteralPath $full) {
            $info = Get-Item -LiteralPath $full
            if ($info.Length -gt 1024) { return 'OK' } else { return 'EMPTY' }
        }
        return 'MISSING'
    }

    $emojiFor = { param($v) switch ($v) { 'OK' { 'OK' } 'EMPTY' { 'WARN' } 'MISSING' { 'FAIL' } 'UNSUPPORTED' { 'N/A policy' } default { 'UNK' } } }

    $lines = New-Object 'System.Collections.Generic.List[object]'
    $today = Get-Date -Format 'yyyy-MM-dd'
    $lines.Add("# Android 디바이스 매트릭스 리포트 — $today")
    $lines.Add('')
    $lines.Add("**생성:** " + (Get-Date).ToString('o'))
    $lines.Add("**런로그:** [android-device-matrix-runlog.json](android-device-matrix-runlog.json)")
    if (Test-Path -LiteralPath (Join-Path $EvidenceDir 'android-device-matrix-analysis.md')) {
        $lines.Add("**숫자 분석:** [android-device-matrix-analysis.md](android-device-matrix-analysis.md)")
    }
    if ($RunLog.apk) { $lines.Add(('**APK:** ``{0}``' -f $RunLog.apk)) }
    if ($RunLog.seedDisplayFormatted) {
        $lines.Add(('**LCD seed:** ``{0}``' -f $RunLog.seedDisplayFormatted))
    } elseif ($RunLog.seedDisplayValue) {
        $lines.Add(('**LCD seed:** ``{0}``' -f $RunLog.seedDisplayValue))
    } else {
        $lines.Add("**LCD seed:** 비활성화")
    }
    if ($RunLog.totalMinutes) { $lines.Add(('**전체 실행:** {0}분' -f $RunLog.totalMinutes)) }
    $lines.Add('')

    $okCount = 0
    $failCount = 0
    $warnCount = 0
    $missingCount = 0
    $unsupportedCount = 0
    $highDumpCount = 0
    $slow10Count = 0
    $slow20Count = 0
    $slow30Count = 0
    $models = @($RunLog.results)

    $lines.Add('## 모델별 판정')
    $lines.Add('')
    $lines.Add('| 슬러그 | 상태 | 세로 Basic | 세로 SCI+ | 가로 Basic | 가로 SCI+ | 부팅 초 | 캡처 초 | dump 호출 |')
    $lines.Add('|---|---|---|---|---|---|---|---|---|')

    foreach ($r in $models) {
        $pB = & $verdictForCapture $r 'portraitBasic'
        $pS = & $verdictForCapture $r 'portraitSci'
        $lB = & $verdictForCapture $r 'landscapeBasic'
        $lS = & $verdictForCapture $r 'landscapeSci'
        foreach ($v in @($pB, $pS, $lB, $lS)) {
            switch ($v) {
                'OK' { $okCount++ }
                'WARN' { $warnCount++ }
                'EMPTY' { $warnCount++ }
                'MISSING' { $missingCount++ }
                'UNSUPPORTED' { $unsupportedCount++ }
            }
        }
        if ($r.status -eq 'failed') { $failCount++ }
        if ($null -ne $r.dumpCalls -and $r.dumpCalls -gt 7) {
            $dumpNote = '{0} HIGH' -f $r.dumpCalls
        } else {
            $dumpNote = '{0}' -f $r.dumpCalls
        }
        if ($null -ne $r.dumpCalls -and $r.dumpCalls -gt 7) { $highDumpCount++ }
        if ($null -ne $r.totalSeconds -and $r.totalSeconds -ge 600) { $slow10Count++ }
        if ($null -ne $r.totalSeconds -and $r.totalSeconds -ge 1200) { $slow20Count++ }
        if ($null -ne $r.totalSeconds -and $r.totalSeconds -ge 1800) { $slow30Count++ }
        $pBLabel = & $emojiFor $pB
        $pSLabel = & $emojiFor $pS
        $lBLabel = & $emojiFor $lB
        $lSLabel = & $emojiFor $lS
        $lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} |' -f $r.slug, $r.status, $pBLabel, $pSLabel, $lBLabel, $lSLabel, $r.bootSeconds, $r.captureSeconds, $dumpNote))
    }

    $lines.Add('')
    $lines.Add('## 요약')
    $lines.Add('')
    $lines.Add("- OK 캡처: $okCount")
    $lines.Add("- WARN 캡처(빈 파일/작은 파일): $warnCount")
    $lines.Add("- 누락 캡처: $missingCount")
    $lines.Add("- 정책상 미지원 캡처: $unsupportedCount")
    $lines.Add("- 실패 모델 행: $failCount")
    $lines.Add("- uiautomator dump 7회 초과 모델(SSOT 10.1 목표): $highDumpCount")
    $lines.Add("- 10분 초과 모델: $slow10Count")
    $lines.Add("- 20분 초과 모델: $slow20Count")
    $lines.Add("- 30분 초과 모델(SLA 실패): $slow30Count")
    $lines.Add('')

    $slowRows = @($models | Where-Object { $null -ne $_.totalSeconds -and $_.totalSeconds -ge 600 } | Sort-Object totalSeconds -Descending)
    if ($slowRows.Count -gt 0) {
        $lines.Add('## 시간 경고 모델')
        $lines.Add('')
        $lines.Add('| 슬러그 | 총 초 | boot | install | launch | capture | dump | notes |')
        $lines.Add('|---|---:|---:|---:|---:|---:|---:|---|')
        foreach ($r in $slowRows) {
            $installSec = if ($r.timings) { $r.timings.installSeconds } else { $null }
            $launchSec = if ($r.timings) { $r.timings.launchSeconds } else { $null }
            $notes = if ($r.notes) { (@($r.notes) -join '<br>') } else { '' }
            $lines.Add("| $($r.slug) | $($r.totalSeconds) | $($r.bootSeconds) | $installSec | $launchSec | $($r.captureSeconds) | $($r.dumpCalls) | $notes |")
        }
        $lines.Add('')
    }

    $failedSlugs = @($models | Where-Object { $_.status -eq 'failed' } | ForEach-Object { $_.slug })
    if ($failedSlugs.Count -gt 0) {
        $lines.Add('## 실패 모델 — 재시도 후보')
        $lines.Add('')
        $lines.Add('```powershell')
        $lines.Add("pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -Slugs $($failedSlugs -join ',')")
        $lines.Add('```')
        $lines.Add('')
    }

    $lines.Add('## 참고')
    $lines.Add('')
    $lines.Add('- 이 리포트는 `Capture-AndroidDeviceMatrix.ps1`가 자동 생성한다(SSOT 9.8).')
    $lines.Add('- 기본 매트릭스 캡처는 LCD 결과에 `1,234,567,890`을 표시해 콤마와 긴 결과 텍스트 여백을 검증한다. 필요할 때만 `-SeedDisplayValue ''''`로 비활성화한다.')
    $lines.Add('- 한 모델이 30분 이상 걸리면 정상 완료로만 보고하지 않고 `timings`와 `notes[]`로 병목을 확인한다. 전체 매트릭스 목표 시간은 30~50분대다.')
    $lines.Add('- `android-device-matrix-analysis.md`의 숫자 게이트는 심각도 하한이다. FAIL/WARN은 이후 시각 검토에서 OK로 낮춰 말하면 안 된다.')
    $lines.Add('- 시각 검증은 숫자 게이트를 대체하지 않고, 그 위에 설명과 우선순위를 덧붙인다.')
    $lines.Add('- 모델별 참고 사항은 `android-device-matrix-runlog.json`의 `notes[]` 필드를 본다.')

    [System.IO.File]::WriteAllLines($ReportPath, $lines.ToArray(), [System.Text.UTF8Encoding]::new($false))
}

$reportPath = Join-Path $evidenceDir 'android-device-matrix-report.md'
try {
    $reportRunLog = Get-Content -LiteralPath $runlogPath -Raw | ConvertFrom-Json
    New-MatrixReport -RunLog $reportRunLog -EvidenceDir $evidenceDir -ReportPath $reportPath
    Write-Host "    Report: $reportPath"
} catch {
    Write-Warning "Matrix report generation failed: $($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber): $($_.InvocationInfo.Line)"
}

Write-Host '==> Matrix complete'
Write-Host "    Total: $totalMin min"
Write-Host "    Results: $($results.Count) entries"
Write-Host ("    OK: {0} | Failed: {1}" -f (($results | Where-Object status -eq 'ok').Count), (($results | Where-Object status -eq 'failed').Count))
Write-Host "    Runlog: $runlogPath"

# Print compact table.
$results | ForEach-Object {
    "{0,-32} {1,-8} pB={2} pS={3} lB={4} lS={5}" -f $_.slug, $_.status,
        ([System.IO.Path]::GetFileName($_.portraitBasic)),
        ([System.IO.Path]::GetFileName($_.portraitSci)),
        ([System.IO.Path]::GetFileName($_.landscapeBasic)),
        ([System.IO.Path]::GetFileName($_.landscapeSci))
} | ForEach-Object { Write-Host "    $_" }
