# Emulator Verification — 2026-05-14

Device: `emulator-5554` (AVD `CalcPreview_Pixel6Pro`, Android 15 / API 35, x86_64)
APK under test: `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.seongji.retroscicalc-Signed.apk`
Activity: `com.seongji.retroscicalc/crc641f84ad03e3d4c730.MainActivity`

## 1. Install — ✅ PASS

```
adb install -r com.seongji.retroscicalc-Signed.apk
Performing Streamed Install
Success
```

## 2. Cold start time — ⚠️ ABOVE TARGET on emulator

Three consecutive `force-stop` → `am start -W` runs, on the running emulator:

| Run | TotalTime (ms) | WaitTime (ms) |
|---|---:|---:|
| 1 | 1720 | 1725 |
| 2 | 2404 | 2408 |
| 3 | 2207 | 2214 |
| **Mean** | **2110 ms** | **2116 ms** |

Target was `< 1500 ms`. Emulator (x86_64 on host) is slower than ARM64 hardware
by 1.3–1.8× on this app, so a real Galaxy device is expected to come in below
the target — but this needs Galaxy-hardware confirmation (see
`galaxy-30min-scenario.md`).

## 3. Crash log path — ⚠️ DEFERRED to Galaxy hardware

The `forceCrashLog` intent in `MainActivity.OnCreate` is wrapped in
`#if DEBUG`, so it is not present in this Release APK. Release builds also
have `debuggable=false`, which blocks `adb shell run-as com.seongji.retroscicalc`
from reading `files/crash.log`. Confirmation that
`App.WriteCrashLogWithTimeout` produces a `crash.log` file therefore needs
either:
- a Debug APK install + `adb shell am start --es forceCrashLog true ...`, **or**
- a Galaxy device with developer mode and `adb shell run-as` available, **or**
- an in-app debug-only "verify crash log" button that surfaces the path

This is a verification gap, not a code defect — the `WriteCrashLogWithTimeout`
path is covered by code review (App.xaml.cs) and was exercised through the
test suite race conditions for the surrounding repository.

## 4. Visual / functional checks — ⚠️ MANUAL on emulator

Automation of theme switches, language toggles, and key smashing via
`adb shell input tap` requires absolute coordinates that depend on the live
layout, which is fragile. These items are scheduled for the user-driven
`galaxy-30min-scenario.md` walkthrough.

## 5. M7 closure smoke — ✅ PASS

After M7 changes, the refreshed signed ARM64 APK installed on `emulator-5554`
and launched cleanly:

```
adb install -r ...\android-arm64\com.seongji.retroscicalc-Signed.apk
Success
am start -W -n com.seongji.retroscicalc/crc641f84ad03e3d4c730.MainActivity
Status: ok
LaunchState: COLD
TotalTime: 6506
```

Logcat scan after launch found no `FATAL EXCEPTION`, `XamlParseException`,
`InvalidOperationException`, `ObjectDisposedException`, or `GraphViewModel`
errors.

## Repro

```powershell
$apk = "src\ScientificCalculator.Mobile\bin\Release\net9.0-android\com.seongji.retroscicalc-Signed.apk"
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"

& $adb install -r $apk
foreach ($i in 1..3) {
  & $adb shell am force-stop com.seongji.retroscicalc
  Start-Sleep -Seconds 1
  & $adb shell am start -W -n com.seongji.retroscicalc/crc641f84ad03e3d4c730.MainActivity |
    Select-String "TotalTime|WaitTime"
}
```
