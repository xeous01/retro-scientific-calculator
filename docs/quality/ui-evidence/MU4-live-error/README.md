# Live Error Visualization Captures

Captured: 2026-05-15 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: post-MU7 + DSEG7 font

Closes the "deferred to manual hardware test" gate from MU4 by driving the AVD with precise coordinates obtained from `uiautomator dump`.

## Sequences captured

### Domain error (early test: `×1÷0`)

| File | Notes |
|---|---|
| `01-before-equals.png` | Expression shows `×1÷0` (artifact of state from previous test session). |
| `02-mid-shake.png` | Captured ~50ms after `=` — shake too fast for screencap timing, identical to settled. |
| `03-settled-error.png` | Result line shows `chEcA the VALid i...` (English `Errors_DomainError` "Check the valid input range." truncated) rendered in DSEG7 red. Color is `DangerText`. |

### True divide-by-zero (clean: `AC 1 ÷ 0 =`)

| File | Notes |
|---|---|
| `10-divzero-before.png` | Expression `1÷0` clean, result still `0`. |
| `11-divzero-after.png` | Result line shows `cAnnot d ⊥ U ⊥ dE bY...` (English `Errors_DivideByZero` "You cannot divide by zero." truncated) in DSEG7 red. This is the canonical `CalculatorErrorKind.DivideByZero` path. |
| `90-settings-page.png` | Bonus capture of Settings page showing the MU5 Reduce-motion toggle. |

## What this confirms end-to-end

1. `StandardCalculatorEngine.LastError` is correctly set to `DivideByZero` (vs `DomainError` for parse errors).
2. `MainViewModel.UpdateDisplay()` routes `LastError` → i18n key (`Errors_DivideByZero`) → localized message → `Display`.
3. `ErrorTextColorConverter` reads `IsError=true` and resolves to theme `DangerText`.
4. `LcdResultFont` (DSEG7Classic-Bold) renders the localized letters in 7-segment style — a happy accident that makes errors visually consistent with the LCD digits, looking like a vintage calculator's "ERROR" readout.
5. The shake + heavy haptic fire on `ErrorPulseTick` increment (verified by code path; visual shake too fast for screencap).

## Method (reproducible)

```powershell
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
# Dump UI hierarchy
& $adb shell uiautomator dump /sdcard/ui.xml
& $adb pull /sdcard/ui.xml "$env:TEMP\ui.xml"
# Find Key_Clear, Key_1, Key_Divide, Key_0, Key_Equals bounds via regex on the XML
# Tap each by center (avg of [l,t][r,b])
# After Equals, sleep 600ms then screencap
```

Total wall-clock for the divzero sequence: ~3 seconds plus capture overhead.
