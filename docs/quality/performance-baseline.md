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

## Implementation Guardrails

- `MainViewModel.RefreshHistory()` is guarded by a 16ms refresh interval for routine display updates.
- History mutations still force-refresh history UI immediately after load, apply, delete, memo edit, and clear.
- `JsonHistoryRepository.SaveAsync()` uses a 500ms debounce and `SemaphoreSlim` guarded file writes.
- Global crash logging is registered through `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, and Android `AndroidEnvironment.UnhandledExceptionRaiser`.

## Notes

The emulator cold-start numbers are above the long-term 1.5s target and should be remeasured on a physical ARM64 Galaxy device before store readiness decisions. This M4 gate focuses on responsiveness, accessibility semantics, release build viability, and crash log existence.
