---
name: android-emulator-fast-loop
description: Use for this MAUI Android project when the user asks to build, install, run, launch, verify, capture, or quickly check the app on the Android emulator. Triggers include Korean/English requests such as "에뮬레이터에 올려줘", "확인해줘", "빌드하고 실행해줘", "빠르게 봐줘", "run on emulator", "capture", or requests to report build/install/launch timings.
---

# Android Emulator Fast Loop

## Core Rule

Use only `scripts/agent-loop/Deploy-AndCapture.ps1` for build, install, launch, stop, uninstall, package listing, tap, orientation, navigation, and capture work. Do not call `dotnet publish`, `adb install`, `adb shell`, `adb exec-out`, or `aapt` directly unless the user explicitly asks for a manual command.

Read `.agent-loop/last-run.json` at the start when timing or previous emulator state matters.

## Development UI Check

For normal development checks on the emulator, prefer the optimized loop:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment
```

This mode is only for Debug emulator `run`. It records `buildSeconds`, `installSeconds`, `installSkipped`, `syncSeconds`, `fastDeployCacheHit`, `launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`, `fallbackUsed`, and `fallbackReason`.

FastDeployment keeps `.agent-loop-apk.sha256` and `.agent-loop-fastdeploy.sha256` markers in the app data. When the local APK hash matches, the script skips install and records `installSkipped=true`. When the local asset manifest matches, the script skips the expensive `.__override__` push/copy step and records `fastDeployCacheHit=true`. Treat a cache-hit `syncSeconds` of roughly 1-3 seconds as the expected optimized range; the 2026-05-20 verified baseline was `37.9s` for the first full push and `1.7s` for the next cached run. If `syncSeconds` remains high, check whether the manifest is changing every run before increasing timeouts.

If FastDeployment fails, trust the script's embedded fallback result. Do not bypass the script to repair the device manually.

If FastDeployment exits nonzero without producing an embedded fallback result, stop and diagnose instead of immediately running the stable embedded loop yourself. Treat errors such as `FastDeployment assets missing for ABI ...`, `INSTALL_FAILED_INSUFFICIENT_STORAGE`, or install-location override failures as build/install/sync infrastructure failures, not app UI verification failures. Report the exact console error and `.agent-loop/last-run.json` state, then take a separate cleanup step only when needed, such as regenerating stale `obj/bin` outputs, freeing emulator storage, or uninstalling before reinstalling.

If captures show `System UI isn't responding`, or repeated launches report `androidWaitTimeMs`/`launchSeconds` above roughly 15 seconds, do not treat it as an app bug first. Check the AVD performance profile. For `CalcPreview_Pixel6Pro`, keep the verification profile near `hw.gpu.enabled=yes`, `hw.gpu.mode=host`, `hw.ramSize=3072M` or higher, `vm.heapSize=512M` or higher, and about `1080x2340` at `420dpi`. The old `1440x3120`/`560dpi`, `1536M` RAM, GPU-off profile can cause System UI ANRs and slow launches. Back up `config.ini` before changing AVD settings, restart the emulator in a visible window, then rerun `launch` and `capture`.

## Stable And Release Checks

Use the stable embedded loop when FastDeployment is not appropriate:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator
```

For this project, emulator app/APK checks default to Debug fast loop even when the user says "APK 올려줘" or "최종 확인" without explicitly asking for Release. Use Release only when the user explicitly says "Release", "배포용", "스토어용", or asks for Galaxy/phone installation.

Use Release universal APK on the emulator only for explicit Release verification:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release
```

Never use FastDeployment for Galaxy, explicit Release, store, phone-install, or compatibility verification.

## Capture Verification

After UI-affecting work, capture the relevant screen:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label <kebab-case>
```

For this calculator, verify the home screen and, when history or startup/lazy UI is relevant, open `HIST` via the script's `tap` action and capture the history overlay too.

Avoid `capture -Both` unless both orientations are genuinely required; it changes emulator rotation.

## Startup Optimization Loop

When the user asks to keep optimizing emulator/startup performance, do not stop by listing "remaining improvements" while safe, concrete optimization candidates are still present. Continue the loop until tests and emulator verification pass and no low-risk immediate cleanup remains.

Use this project-specific order before attempting larger rewrites:

1. Remove startup work for UI that is not visible on first launch. Lazy-create overlays and secondary workflows such as history, coachmark, settings-like sheets, and search-heavy panels.
2. Keep persisted data loading split by first-screen need. Startup may update the LCD mini preview, but full history collections should populate when `HIST` opens.
3. Keep first-screen bindings allocation-light. Cache derived mini-history label lines instead of recomputing them in label getters.
4. Trim unreferenced app-level resources from `App.xaml`, especially old button style systems that no current mobile XAML resolves.
5. Add or update regression tests for every optimization so hidden UI, expanded collections, and unused resource keys do not return.

Only report a remaining improvement as deferred when it is high risk, needs a larger design split, requires manual product judgment, or no longer has a clear safe patch. In that case, say why it was not applied now.

## Final Report

Report:

- Test result count.
- Deploy mode used.
- `build/install/sync/launch` seconds.
- Android `TotalTime` and `WaitTime`.
- Whether fallback was used and why.
- Whether install was skipped (`installSkipped=true`) because the APK hash already matched.
- Whether FastDeployment used the cached sync path (`fastDeployCacheHit=true`) or had to perform a full asset push.
- Capture paths.
- Remaining bottleneck or risk.
