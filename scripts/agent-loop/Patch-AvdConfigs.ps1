[CmdletBinding()]
param(
    [string]$ManifestPath,
    [switch]$DryRun,
    [switch]$Restore
)

# In-place patcher for existing Android Matrix AVDs. Reads the manifest at
# scripts/agent-loop/android-device-matrix.json and applies hw.ramSize / vm.heapSize /
# hw.cpu.ncore to each `.android-device-matrix/<avd>.avd/config.ini`.
#
# Every modified config.ini gets a config.ini.bak (created once per AVD). Use -Restore to
# revert to the .bak. -DryRun prints what would change without writing.
#
# Run this once after pulling a manifest that bumps Fold/tablet/high-density AVD specs.
# It is idempotent: running twice is a no-op.

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

if (-not $ManifestPath) { $ManifestPath = Join-Path $RepoRoot 'scripts\agent-loop\android-device-matrix.json' }
if (-not (Test-Path $ManifestPath)) { throw "Manifest not found: $ManifestPath" }

$avdHome = Join-Path $RepoRoot '.android-device-matrix'
if (-not (Test-Path $avdHome)) { throw "AVD home not found: $avdHome (run Create-AndroidDeviceMatrix.ps1 first)" }

$manifest = Get-Content $ManifestPath -Raw | ConvertFrom-Json

$summary = @()
foreach ($entry in $manifest) {
    $avdName = $entry.avdName
    $cfg = Join-Path $avdHome "$avdName.avd\config.ini"
    if (-not (Test-Path $cfg)) {
        Write-Host "SKIP $avdName : config.ini not found at $cfg"
        $summary += [pscustomobject]@{ avd = $avdName; action = 'skip'; reason = 'missing-config' }
        continue
    }

    $bak = "$cfg.bak"

    if ($Restore) {
        if (Test-Path $bak) {
            if ($DryRun) {
                Write-Host "DRY $avdName : would restore $cfg from $bak"
            } else {
                Copy-Item -LiteralPath $bak -Destination $cfg -Force
                Write-Host "RESTORED $avdName : config.ini <- config.ini.bak"
            }
            $summary += [pscustomobject]@{ avd = $avdName; action = 'restored' }
        } else {
            Write-Host "SKIP $avdName : no .bak to restore from"
            $summary += [pscustomobject]@{ avd = $avdName; action = 'skip'; reason = 'no-bak' }
        }
        continue
    }

    # Forward patch.
    $ncore = if ($entry.PSObject.Properties.Match('ncore').Count -gt 0 -and $entry.ncore) { [int]$entry.ncore } else { 4 }
    $targets = [ordered]@{
        'hw.ramSize'    = "$($entry.ramMb)M"
        'vm.heapSize'   = "$($entry.heapMb)M"
        'hw.cpu.ncore'  = [string]$ncore
    }

    $lines = Get-Content $cfg
    $current = @{}
    foreach ($line in $lines) {
        foreach ($key in $targets.Keys) {
            if ($line -match "^\s*$([regex]::Escape($key))\s*=\s*(.*)$") {
                $current[$key] = $matches[1].Trim()
            }
        }
    }

    $changes = @()
    foreach ($key in $targets.Keys) {
        $want = $targets[$key]
        $have = $current[$key]
        if ($have -ne $want) {
            $changes += "$key : '$have' -> '$want'"
        }
    }

    if ($changes.Count -eq 0) {
        Write-Host "OK    $avdName : already at target spec"
        $summary += [pscustomobject]@{ avd = $avdName; action = 'noop' }
        continue
    }

    Write-Host "PATCH $avdName :"
    foreach ($c in $changes) { Write-Host "        $c" }

    if ($DryRun) {
        $summary += [pscustomobject]@{ avd = $avdName; action = 'dryrun'; changes = $changes }
        continue
    }

    # Create .bak once per AVD (preserve original).
    if (-not (Test-Path $bak)) {
        Copy-Item -LiteralPath $cfg -Destination $bak -Force
        Write-Host "        backup: $bak"
    }

    $seen = @{}
    $newLines = foreach ($line in $lines) {
        $matched = $false
        foreach ($key in $targets.Keys) {
            if ($line -match "^\s*$([regex]::Escape($key))\s*=") {
                $seen[$key] = $true
                $matched = $true
                "$key = $($targets[$key])"
                break
            }
        }
        if (-not $matched) { $line }
    }
    foreach ($key in $targets.Keys) {
        if (-not $seen.ContainsKey($key)) {
            $newLines += "$key = $($targets[$key])"
        }
    }
    Set-Content -LiteralPath $cfg -Value $newLines -Encoding ASCII
    Write-Host "        wrote $cfg"
    $summary += [pscustomobject]@{ avd = $avdName; action = 'patched'; changes = $changes }
}

Write-Host ''
Write-Host '==> Summary'
$summary | ForEach-Object {
    $changes = if ($_.changes) { " (" + ($_.changes -join '; ') + ")" } else { '' }
    "{0,-40} {1}{2}" -f $_.avd, $_.action, $changes
} | ForEach-Object { Write-Host "    $_" }
