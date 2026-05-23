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

When the AVD config already meets the recommended profile (RAM 3072M+, GPU host) but `System UI isn't responding` keeps reappearing or launch sits near 15 seconds, the most likely cause is a stale AVD snapshot. Recovery: `adb -s <serial> emu kill` → relaunch via `emulator.exe -avd <AVD> -no-snapshot-load -no-boot-anim` → wait for `sys.boot_completed=1` and then **wait an extra 20-25 seconds** for the system UI to settle before launching the app. This is especially required for Fold-class AVDs such as `CalcPreview_Fold7_6`. Only if launches still exceed 15 seconds after a cold boot should you suspect the AVD `config.ini` or host resource pressure.

`Deploy-AndCapture.ps1` has a known FastDeployment first-install regression under PowerShell `$ErrorActionPreference='Stop'`: the script calls `run-as $Package cat files/.agent-loop-apk.sha256` before install, and when the app is not yet installed (or the marker is missing) the resulting `run-as: unknown package` / `cat: ... No such file or directory` stderr causes PowerShell to terminate the script early. Recovery procedure: ① build a self-contained Debug APK with `dotnet publish src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj -f net9.0-android -c Debug -p:RuntimeIdentifier=android-x64 -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormat=apk -p:UseSharedCompilation=false /nr:false`, ② install it manually with `adb install --no-incremental -r <apk>`, ③ subsequent runs of `Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment` then succeed because the package and marker file exist. `Action all -Target emulator` does NOT auto-add `EmbedAssembliesIntoApk=true` in Debug, so its APK immediately SIGABRTs with `No assemblies found in '/data/user/0/<pkg>/files/.__override__/<abi>'`. Use `Action all` only for Release verification; for Debug emulator checks default to `Action run` (Embedded) or the embedded publish workaround above.

## Stable And Release Checks

Use the stable embedded loop when FastDeployment is not appropriate:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator
```

The emulator Debug APK must be built with `RuntimeIdentifier=android-x64`. If the app immediately closes and logcat shows `libmonosgen-2.0.so not found`, treat it as an emulator ABI packaging/deploy-loop failure, not an app UI failure.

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

## Android Device Matrix (광범위 UI 회귀 검증)

이 SKILL은 **단일 AVD** 빠른 루프용이다. 사용자가 "전 매트릭스 돌려줘", "모든 폰 캡처", "버킷 검증", "9개 폰 다 확인" 같이 9개 AVD를 한꺼번에 도는 광범위 검증을 요청하면 이 SKILL이 아니라 **SSOT**를 따른다.

→ `docs/agents/emulator-loop.md` "9. Android 디바이스 매트릭스 사용법" + "10. 무인 매트릭스 ANR 회귀 방지".

핵심 규칙 (SSOT의 요약):
- 매트릭스 실행은 `scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1`만 호출. 직접 `adb install` / `emulator -avd` / `adb shell input tap`으로 흉내내지 않는다. 무인 가드(install 재시도, ANR 30초 대기, uiautomator dump 8초 간격 캡)가 빠진다.
- **매트릭스는 기본 헤드리스(`-no-window`)** 라서 사용자 데스크탑에 emulator GUI 창이 안 뜬다. 이 SKILL의 단일 AVD 절차(`Deploy-AndCapture.ps1`)는 GUI 유지 그대로. 두 흐름을 헷갈리지 말 것. 매트릭스 디버깅용으로 GUI를 보고 싶을 때만 `-Headed` 플래그.
- 매트릭스 실행 후 사용자가 별도 요청 없어도 항상 `docs/quality/ui-evidence/<날짜>/android-device-matrix-report.md`를 시각 검증과 함께 자동 작성한다 (SCI/SCI+ 구분, 키 표시, 잘림 0, runlog의 dump 호출 카운트 포함).
- 매트릭스 무인 실행 중 사용자가 "System UI isn't responding" 스크린샷이나 진행 정지를 보고하면 즉시 매트릭스 kill이나 'Wait' 탭이나 에뮬레이터 강제 재시작 같은 외부 개입을 하지 않는다. 먼저 매트릭스 로그를 tail해 어느 단계인지 확인하고, 무인 가드가 자동 복구 중일 수 있으니 30초 추가 대기를 권유한 뒤 그래도 진행 안 되면 사용자에게 보고하고 결정 받는다.
- AVD `config.ini` 직접 편집 금지. 변경은 `scripts/agent-loop/Patch-AvdConfigs.ps1`을 통해서만 (`-DryRun`/`-Restore` 지원, `.bak` 자동 백업). Fold/태블릿/고밀도 AVD는 `ramMb=4096`, `heapMb=768`, `ncore=6` 필수.
- 일부 모델만 재시도는 `-Slugs slug1,slug2`. "이전 거 다 지우고 다시"는 산출물 4종 (`*.png`, `*.meta.json`, `*-uidump.xml`, `*runlog.json`) + 리포트 md를 함께 삭제 후 매트릭스 재실행.
