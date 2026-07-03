---
name: android-emulator-fast-loop
description: Use for this MAUI Android project when the user asks to verify, capture, analyze, build, install, run, launch, or quickly check the Android app. Triggers include "확인해줘", "캡처", "분석", "전체 폰", "갤럭시 S22 기준", "에뮬레이터에 올려줘", "run on emulator", or build/install timing requests.
---

# Android Emulator And Matrix Loop

## Core Rule

Use `scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1` for Android UI verification/capture/analysis, including single phone-class subset checks. Use `scripts/agent-loop/Deploy-AndCapture.ps1` for visible single-device build, install, launch, stop, uninstall, package listing, tap, orientation, navigation, and one-off interactive capture work. Do not call `adb install`, `adb shell`, `adb exec-out`, or `aapt` directly unless the user explicitly asks for a manual command.

Read `.agent-loop/last-run.json` at the start when timing or previous emulator state matters.

Never use `adb -e` in this project. Matrix and visible loops can leave more than one emulator connected (`emulator-5554`, `emulator-5556`, etc.), so `adb -e shell ...` can loop with `adb.exe: more than one emulator`. Every ADB command, including script additions, must target `-s <serial>` or pass the script's `-DeviceSerial`/current `$serial`. Before automated capture/matrix work, clean up connected emulator serials so the matrix owns the AVD lifecycle before booting the target AVD. Before a single visible-emulator task without `-DeviceSerial`, automatically clean stale `DeviceMatrix_*` headless AVDs; if more than one normal visible emulator remains, do not pick one arbitrarily and require an exact serial.

## Build-Skip Rule

If the user asks to put an already-built app on an emulator/phone for confirmation, do not rebuild just out of habit. When no code/resources changed after the last suitable APK was built and the APK matches the target ABI, use `-SkipBuild` and reuse it. Build only when the user asks for a fresh current-code build, when code/resources changed, or when the target APK is missing/stale/wrong ABI.

For emulator confirmation with an existing Debug x64 APK:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target emulator -Configuration Debug -SkipBuild
```

For Galaxy quick confirmation with an existing Debug ARM64 embedded APK:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug -SkipBuild
```

The emulator `android-x64` Debug APK cannot be installed on a Galaxy ARM64 phone; use the Debug ARM64 embedded APK for phones. Debug ARM64 builds must include `-p:EmbedAssembliesIntoApk=true`; otherwise the phone can crash with `No assemblies found in '/data/user/0/com.silverbell.retroscicalc/files/.__override__/arm64-v8a'`.

## Default UI Check: Unattended Matrix

For Android UI verification, capture, and analysis requests, use the unattended matrix pipeline by default, even when the user asks for a single phone class. Follow `docs/agents/emulator-loop.md` section 9.

- After XAML/dp/layout-calculation changes, run Tier 0 first when practical: `scripts/agent-loop/Verify-LayoutSpec.ps1`. This is emulator-free and catches scale/gap/font/stroke/radius drift against `LayoutSpecSnapshot.json`, including S22 current protection. If a geometry candidate needs a faster prefilter, run `scripts/agent-loop/Measure-LayoutOracle.ps1 -Slug <slug> -Mode <basic|sci> -Orientation <portrait|landscape>`. Layout Oracle v1 trusted coverage is limited to `representativeColumnGapDp` and `representativeRowGapDp`; `lcdToFirstRowGapDp`, A gap, divider/result/ink y-position, and all Android text rasterization remain advisory or emulator-required. It is not PNG evidence and does not replace Tier 1/2 Android screenshot capture.
- "전체 폰", "모든 포맷", "9개 폰 다" -> run all supported devices and include an S22 Ultra current-code comparison capture, but do not overwrite protected S22 baseline evidence.
- "갤럭시 S22 Ultra", "SM-S908N", "사용자 울트라 기준" -> capture current code separately and compare against existing baseline evidence; do not overwrite the baseline.
- "S22 기준 원본 갱신", "S22 baseline refresh" -> only then refresh protected baseline evidence.
- "갤럭시 S22", "Pixel 7a", "작은 일반 폰" -> `-Slugs pixel_7a_compact`.
- "갤럭시 S24" -> `-Slugs pixel_8_standard`.
- "S24 Ultra/S25 Ultra" -> `-Slugs samsung_s24_ultra_dense`.
- "Z Flip 접힘/커버" -> 앱 실행/캡처 금지, `unsupported_by_policy`로 보고.
- "Fold 접은/외부" -> `-Slugs zfold7_outer_narrow`, portrait 세로 계산기 단일 화면만. landscape 가로는 미지원/skip.
- "Fold 펼친/내부" -> `-Slugs zfold7_inner_split`, portrait 세로 계산기 단일 화면만. landscape 가로는 미지원/skip.
- "태블릿/Galaxy Tab" -> `-Slugs tab_s9_tablet`.

The matrix is headless by default, saves screenshots/meta/runlog/report under `docs/quality/ui-evidence/<date>/`, and generates `android-device-matrix-report.md`. Once preflight has passed, do not stop midway because one AVD fails. Let the script record `status=failed`, continue to the remaining models, then retry failed slugs or report them.

Matrix timing is part of the evidence. Full matrix target time is 30-50 minutes. A single model must not sit in boot/connect/capture for 30+ minutes. If a model exceeds 10/20/30 minutes, use runlog timing notes (`timing_warn_10min`, `timing_warn_20min`, `timing_sla_failed`) to report the exact stage. If boot/connect cannot reach `adbOnline` within the script cap, mark that slug failed and continue. Before every row and after any timeout/interruption, check for orphan `DeviceMatrix_*` headless `emulator.exe`/`qemu-system-x86_64-headless.exe` processes and terminate only those matrix-owned processes. Boot/connect root-cause evidence must come from runlog `bootHeartbeats[]` (`adbDevicesTimedOut`, `adbRows.state`, `matrixProcessCount`, `reason`) and `bootRecoveryActions[]`, not from guessing. Treat `INSTALL_FAILED_INSUFFICIENT_STORAGE` as an AVD userdata state problem: confirm the slug's `userdata-qemu.img.qcow2`/partition state, wipe only that slug's userdata overlay, then retry that slug.

`-FastMatrix` is a development-loop matrix mode, not a reduced-capture mode. It still captures every supported state (`portraitBasic`, `portraitSci`, `landscapeBasic`, `landscapeSci`) and still installs the current Debug x64 APK on every AVD; `installSkipped` is expected to remain `false`. Its speed target is boot/kill/reuse cost only. A same-slug running AVD may be reused, and a successful single-slug FastMatrix may keep that emulator alive for the next same-slug run. Full/multi-slug FastMatrix must use sequential safety mode and avoid leaving many AVDs alive at once; check runlog for `matrixMode=FastMatrix`, `apkHash`, `reusedAvd`, `keptAlive`, and `fast_matrix_multi_slug_keepalive_disabled`. Use cold matrix for final release evidence, baseline updates, or any check that must fully exclude previous emulator state.

Android size policy is fixed by `docs/agents/emulator-loop.md` section 11: `galaxy_s22_ultra_user` / SM-S908N / commit `fef64ce` is the immutable baseline. Protect baseline evidence from overwrite, but include S22 current-code comparison captures in all-size verification so regressions are visible. Other supported screens must use non-uniform `scaleX`/`scaleY` for layout boxes: coordinates, container width/height, padding, and gaps scale. Strong gap rule: LCD bounds mean the LCD outer panel/frame, not the inner glass/result text bounds; button bounds exclude shadow. Top/bottom frame spaces are `A` gaps and must remain balanced. `LCD outer bottom -> first button row top` is a `C` gap like row gaps; row gaps and column gaps must match S22 baseline scaled by `scaleY`/`scaleX` within tolerance. Calculator rounded outer border thickness, LCD border thickness, button border thickness, divider strokes, calculator/LCD/button corner radius, and shadow offset/radius must scale from the S22 baseline with `scaleUniform = min(scaleX, scaleY)`, not with independent X/Y values. The calculator rounded outer border, LCD border, and button border must each have equal horizontal and vertical stroke thickness within the same model; radius/shadow must remain isotropic, not elliptical. The frame band inset between the outer calculator shell and the LCD outer border (shell `Padding`) is border-like and also scales isotropically with `scaleUniform` (horizontal inset = vertical inset, gate `lcdInsetLeftOverTopInset ≈ 1.0`), never fixed-dp and never `scaleX`/`scaleY`-independent; LCD glass inner text padding is excluded. Font size must scale with the scaled LCD/button/control size: LCD fonts follow LCD height ratio, and button/toolbar/scientific key fonts follow button row height ratio. `Lcd_Result` result font shrinks only for vertical/result-height pressure, never for horizontal width pressure alone; button/toolbar/scientific key labels may still use width-driven clamp to prevent clipping. Text glyph horizontal width must not stretch with `scaleX` or `scaleY`; text containers follow `scaleX`; never use global text `ScaleX > 1`. In landscape, every non-`=` button in the same capture, including `SCI/DEG/HIST/MEMO/SET`, must have the same vertical height. Do not change the S22 baseline to satisfy another device. Do not revive Fold/Tablet calculator+history split.

After matrix capture, numeric visual QA must run through `scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1`. Its `FAIL`/`WARN` verdicts are a severity floor; do not describe those captures as OK.

Do not report a matrix `Overall: PASS` as final approval until original-resolution PNGs have been visually inspected for text fit. The analyzer can miss button label clipping caused by bad font scaling. Before saying "완료", inspect at least the high-risk supported buckets (`lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, `tab_s9_tablet`) in all captured supported modes/orientations. Any button label clipped by the visible button body, excluding shadow, makes that capture `FAIL` even if the matrix report says `PASS`.

Before final reporting, keep only the final PNG set in the evidence date folder. Use the latest `android-device-matrix-runlog.json` as the source of truth and preserve only PNG paths listed in `portraitBasic`, `portraitSci`, `landscapeBasic`, and `landscapeSci`. Delete older/intermediate PNGs from the same date folder so users and agents do not mistake stale captures for final evidence. Preserve `*.meta.json`, `*-uidump.xml`, analysis JSON/MD, report MD, and runlog JSON unless the user explicitly asks to clean those too.

Use the visible single-AVD loop only when the user explicitly wants to interact with the emulator window, asks only to relaunch/stop/uninstall/list packages, or when a non-UI fast deploy timing check is the actual task:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment
```

For single visible-emulator loops with `-Target emulator` and no `-DeviceSerial`, `Deploy-AndCapture.ps1` starts the default visible AVD `CalcPreview_Pixel6Pro` when no emulator is connected. If exactly one emulator is already connected it is reused and `last-run.json` records `emulatorReused=true` plus `emulatorBootSeconds=0`. If multiple normal visible emulators remain, pass `-DeviceSerial`.

The visible fast mode is only for Debug emulator `run`. It records `buildSeconds`, `installSeconds`, `installSkipped`, `syncSeconds`, `fastDeployCacheHit`, `launchSeconds`, `androidTotalTimeMs`, `androidWaitTimeMs`, `fallbackUsed`, and `fallbackReason`.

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

For this project, emulator app/APK checks default to Debug fast loop even when the user says "APK 올려줘" or "최종 확인" without explicitly asking for Release. Galaxy/phone quick checks also default to Debug ARM64 embedded APK. Use Release only when the user explicitly says "Release", "배포용", "스토어용", or "최종 호환성 확인".

Use Release universal APK on the emulator only for explicit Release verification:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action all -Target emulator -Configuration Release
```

Never use FastDeployment for Galaxy, explicit Release, store, phone-install, or compatibility verification. For Galaxy quick checks, use Debug ARM64 embedded APK install/reinstall, preferably with `-SkipBuild` when the existing APK is suitable.

## Capture Verification

After UI-affecting work, prefer a matrix or matrix-subset capture. Use direct `Deploy-AndCapture.ps1 -Action capture` only for a visible emulator session the user explicitly asked to keep interactive:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label <kebab-case>
```

For this calculator, matrix captures cover Basic and SCI+ in portrait and landscape. When history/settings/graph-specific screens are relevant and the matrix script does not navigate there yet, note that limitation in the report and use a targeted visible-loop capture only if needed.

Avoid `capture -Both` unless both orientations are genuinely required. On emulators it restores the normal portrait interactive state afterward. On Galaxy physical devices it may temporarily set portrait/landscape rotation for capture, then must restore the original rotation settings.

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

## Android Device Matrix

이 SKILL의 기본 UI 검증 경로는 매트릭스다. 사용자가 "확인해줘", "캡처", "분석", "전체 폰", "버킷 검증", "갤럭시 S22 기준"처럼 Android UI 확인을 요청하면 **SSOT**의 매트릭스 절차를 따른다.

→ `docs/agents/emulator-loop.md` "9. Android 디바이스 매트릭스 사용법" + "10. 무인 매트릭스 ANR 회귀 방지".

핵심 규칙 (SSOT의 요약):
- 매트릭스 실행은 `scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1`만 호출. 직접 `adb install` / `emulator -avd` / `adb shell input tap`으로 흉내내지 않는다. 무인 가드(install 재시도, ANR 30초 대기, uiautomator dump 8초 간격 캡)가 빠진다.
- **매트릭스는 기본 헤드리스(`-no-window`)** 라서 사용자 데스크탑에 emulator GUI 창이 안 뜬다. 매트릭스 디버깅용으로 GUI를 보고 싶을 때만 `-Headed` 플래그.
- 매트릭스 실행 후 사용자가 별도 요청 없어도 항상 `docs/quality/ui-evidence/<날짜>/android-device-matrix-report.md`와 `fail-list-<YYYY-MM-DD>.md`를 자동 작성한다. `fail-list`는 `docs/quality/ui-evidence/2026-06-02/fail-list-2026-06-02.md` 형식을 따른다: 최종 게이트 집계, 신규/기존 회귀 구분, FAIL 클러스터별 섹션, `# / PNG / 현상` 표, 클러스터 요약, 절대 evidence 경로를 포함한다. `unsupported_by_policy`는 FAIL로 세지 않는다. FAIL이 0건이어도 `FAIL 캡처 없음` 리포트를 만든다.
- 한 AVD가 실패해도 중간 중단하지 않는다. 실패는 runlog/report에 남기고 다음 AVD로 계속 간다. 전체 종료 후 실패 슬러그만 `-Slugs`로 재시도한다.
- `Analyze-AndroidDeviceMatrix.ps1` 숫자 게이트 결과를 먼저 읽는다. LCD clipping, key min size, overlap, SCI+ visible 중 `FAIL`/`WARN`이 있으면 "문제없음"이라고 쓰지 않는다.
- 매트릭스는 캡처 전 안정화 게이트를 반드시 통과해야 한다. 각 캡처 직전에 `SurfaceFlinger` 응답, ANR focus 부재, 앱 focus 유지(`com.silverbell.retroscicalc`)를 3회 연속 확인한 뒤에만 PNG를 저장한다. post-boot/pre-install, post-launch/pre-capture-sequence, pre-capture, pre-recapture 단계에서 이 게이트를 생략하지 않는다.
- 캡처 이미지에 `System UI isn't responding`, `<앱 이름> isn't responding`, `Application Not Responding` 팝업이 보이면 그 PNG는 즉시 무효다. 비교/분석/보고에 쓰지 말고, 스크립트가 해당 파일을 삭제한 뒤 ANR을 `Wait` 처리하고 같은 라벨로 다시 캡처해야 한다. ANR 오염 캡처를 증거 폴더에 남겨서 사용자가 다시 보게 만들지 않는다.
- 매트릭스 AVD는 캡처 전 항상 3-button navigation을 적용해 실기기 Galaxy의 오른쪽 내비게이션/inset 비교와 맞춘다. 제스처 바가 아래에 남아 있는 캡처는 실제 폰 비교용으로 쓰지 않는다.
- 매트릭스 무인 실행 중 사용자가 "System UI isn't responding" 스크린샷이나 진행 정지를 보고하면 즉시 매트릭스 kill이나 'Wait' 탭이나 에뮬레이터 강제 재시작 같은 외부 개입을 하지 않는다. 먼저 매트릭스 로그를 tail해 어느 단계인지 확인하고, 무인 가드가 자동 복구 중일 수 있으니 30초 추가 대기를 권유한 뒤 그래도 진행 안 되면 사용자에게 보고하고 결정 받는다.
- AVD `config.ini` 직접 편집 금지. 변경은 `scripts/agent-loop/Patch-AvdConfigs.ps1`을 통해서만 (`-DryRun`/`-Restore` 지원, `.bak` 자동 백업). Fold/태블릿/고밀도 AVD는 `ramMb=4096`, `heapMb=768`, `ncore=6` 필수.
- 일부 모델만 재시도는 `-Slugs slug1,slug2`. "이전 거 다 지우고 다시"는 산출물 4종 (`*.png`, `*.meta.json`, `*-uidump.xml`, `*runlog.json`) + 리포트 md를 함께 삭제 후 매트릭스 재실행.
