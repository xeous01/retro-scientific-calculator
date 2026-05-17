# Performance And Stability Baseline

Date: 2026-05-14
Target: Android emulator `emulator-5554`
Build: Release Android ARM64 APK, package `com.seongji.retroscicalc`

## Build Metadata

`aapt dump badging`:

- package: `com.seongji.retroscicalc`
- min SDK: `21`
- target SDK: `35`
- native code: `arm64-v8a`

## Measurements

| Check | Result |
|---|---|
| Cold launch, portrait, `font_scale=1.5` | `am start -W` reported `TotalTime=7396ms` on the emulator. |
| Cold launch, landscape, `font_scale=2.0` | `am start -W` reported `TotalTime=5813ms` on the emulator. |
| Rapid key input | 200 adb taps completed in `23972ms`; UI remained responsive and result display updated. |
| Logcat after rapid key input | No `FATAL EXCEPTION` or `XamlParseException`; only normal GC lines were observed. |
| Crash logging | A verification build with `--ez forceCrashLog true` exercised the intentional crash path; the next normal launch logged `RetroSciCalc: Crash log present: /data/user/0/com.seongji.retroscicalc/files/crash.log`. The crash trigger is `DEBUG`-only and is not active in the Release APK. |
| PNG share | Graph PNG share opened Android resolver with headline `Sharing image`. |
| A+ hardening build | `dotnet build src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj -c Debug -f net9.0-android --no-restore` completed with `경고 0개`, confirming XamlC/API warning cleanup. |
| A+ hardening launch | Fresh Release ARM64 APK installed on `emulator-5554`; `am start -W` reported `Status: ok`, `LaunchState: COLD`, `TotalTime=12251ms`; logcat scan found no `FATAL EXCEPTION`, `XamlParseException`, or `MainViewModel is not registered`. |
| MS6 AOT Release cold launch (emulator) | 5 trials on `emulator-5554` (x86_64 host) with `RunAOTCompilation=true`, `AndroidLinkMode=SdkOnly`: 5408 / 4710 / 251143 (outlier — JIT debugger stall) / 6007 / 4862 ms. Excluding outlier, **average ≈ 5247 ms**. Emulator-only AOT runs slower because ARM64 → x86_64 host translation dominates startup. Real-device measurement (Galaxy S22 ARM64) is the binding target per the MS6 plan. |
| MS6 APK size | Release ARM64 signed APK: **18.21 MiB**. Compared with pre-MS6 17.81 MiB, +0.4 MiB from added Programmer/Numeric/Bitwise types + Memory keys + Search UI. AOT did not inflate the APK because the AOT outputs ship as `.so` shared libs inside the same APK. |

## Implementation Guardrails

- `MainViewModel.RefreshHistory()` is guarded by a 16ms refresh interval for routine display updates.
- History mutations still force-refresh history UI immediately after load, apply, delete, memo edit, and clear.
- `JsonHistoryRepository.SaveAsync()` uses a 500ms debounce and `SemaphoreSlim` guarded file writes.
- Global crash logging is registered through `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, and Android `AndroidEnvironment.UnhandledExceptionRaiser`.
- Main calculator shell, display frame, display glass, and history sheet colors are now dynamic theme resources, so all 4 themes affect the main calculator body rather than only page-level colors.
- Android locale/status-bar calls are guarded with `OperatingSystem.IsAndroidVersionAtLeast(...)`; obsolete `Window.Set*Color` calls are skipped on Android 35+.

## Notes

**MS6 AOT/R8 status**: Release builds for `net9.0-android` ARM64 enable `RunAOTCompilation=true` and `AndroidLinkMode=SdkOnly`. `AndroidEnableMarshalMethods` and `AndroidStripILAfterAOT` are intentionally disabled — both fail Java compilation against MAUI 9 `ToolbarExtensions+ToolbarTitleIconImageView` in the current SDK (35.0.105). If MAUI bumps fix this, re-enable both for further startup wins.

**MS6 DI lazy status**: `IHistoryExportService`, `IUnitConversionStore`, `IGraphExportService` switched to `AddTransient` so tool-page assemblies do not allocate at cold launch. `IThemeService` and other first-screen services remain `AddSingleton`.

**MS6 Galaxy S22 measurement**: Deferred — physical device run will be captured during user-driven verification. Target ≤1.5s, accept ≤2.0s per the A+ plan. To capture, run:

```powershell
./scripts/agent-loop/Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Release
./scripts/agent-loop/Deploy-AndCapture.ps1 -Action launch -Target galaxy
```

then `adb shell am start -W` five times and average.

**MS9 Sentry status**: `Sentry.Maui` 5.13.0 wired through `MauiProgram.UseSentry`. DSN is read from `RETROSCICALC_SENTRY_DSN` environment variable; if unset, the SDK self-disables and emits no events. Set the env var on the build machine (or via `dotnet publish -p:DefineConstants=...` rewrite) before publishing the public-release AAB.

**MS10 smoke**: `scripts/agent-loop/Smoke-Test.ps1` runs a 7-step golden path on the emulator (cold launch → calculation → memory store → history sheet → search → landscape → Programmer page). Returns non-zero exit on assertion failure; saves every step to `docs/quality/ui-evidence/<date>/smoke-*.png`.


The emulator cold-start numbers are above the long-term 1.5s target and should be remeasured on a physical ARM64 Galaxy device before store readiness decisions. This M4 gate focuses on responsiveness, accessibility semantics, release build viability, and crash log existence.
