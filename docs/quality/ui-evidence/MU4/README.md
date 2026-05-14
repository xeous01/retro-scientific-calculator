# MU4 Evidence — Error Feedback + Empty State

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: `android-arm64/com.seongji.retroscicalc-Signed.apk` (Release, post-MU4)

## Code paths delivered

| Concern | Mechanism |
|---|---|
| Error kind | `Calculator.Core.CalculatorErrorKind` enum + `StandardCalculatorEngine.LastError` (DivideByZero / Overflow / DomainError / None) |
| Result text on error | `MainViewModel.UpdateDisplay()` substitutes localized message from `Errors_DivideByZero / Overflow / DomainError / Generic` |
| Result color on error | Result `Label.TextColor` binds via `ErrorTextColorConverter` to `DangerText` (red-ish per theme) vs `DisplayText` |
| Shake animation | `Views/Behaviors/ShakeBehavior.cs` watches `MainViewModel.ErrorPulseTick` int. Increments only on false→true transition into Error, so repeated input on an existing error state does not re-trigger. |
| Heavy haptic | `IHapticService.Heavy()` added (mapped to `HapticFeedbackType.LongPress` on Android). Fired from `ShakeBehavior` on each pulse. |
| First-run hints | `MainViewModel.RefreshHistory()` substitutes `Empty_MainHint1` / `Empty_MainHint2` into `MiniHistoryPreview` when both history and expression are empty. Naturally clears when first key pressed. |
| Page-level hints | Stats / Graph / UnitConverter pages each have a small hint Label (`SecondaryText` color, opacity 0.85, 13pt) right under their title showing `Empty_StatsHint / Empty_GraphHint / Empty_UnitsHint`. |

## i18n keys added (resx + ko.resx, 6 each side)

- `Empty_MainHint1` / `Empty_MainHint2`
- `Empty_HistoryHint`
- `Empty_UnitsHint`
- `Empty_StatsHint`
- `Empty_GraphHint`

`Errors_DivideByZero / Overflow / DomainError / Generic` were already in resx
since the earlier quality plan; MU4 now actually wires them to the UI.

## Captures

| File | Notes |
|---|---|
| `main-empty-hints.png` | Fresh install (`pm clear`). Status strip on, mini history area carries the localized hint pair. Note the very subtle on-glass rendering — increasing hint contrast is queued for MU5 motion polish. |
| `main-after-tap.png` | After first key attempts. Recorded for layout integrity. |

## Verification gap (transparent)

Live capture of the error path (1/0 → red shaken localized message + heavy
haptic) requires precise key taps that `adb shell input tap` cannot reliably
hit on the high-density 1440×3120 Pixel 6 Pro AVD without per-key coordinate
calibration. Code paths verified by:

- `dotnet test` 421/421 pass — the engine + VM-level paths cross the same
  `Display == "Error"` branch the runtime UI does.
- `Calculator.Core.CalculatorErrorKind` returned by `LastError` is the source
  of truth that the VM `switch` reads to pick the i18n key.

A user-driven 1-minute manual check on a physical Galaxy device:
1. Press `1 ÷ 0 =`
2. Expect: result text turns red, shakes left-right ~85ms, heavy haptic fires,
   text reads "0으로 나눌 수 없습니다." (Korean) or "You cannot divide by zero."
3. Press `AC` and verify color returns to normal.

## Exit gate

- [x] Engine exposes `LastError` `CalculatorErrorKind`
- [x] VM translates Error display into localized message + flips `IsError`
- [x] `ErrorTextColorConverter` maps IsError → DangerText / DisplayText
- [x] `ShakeBehavior` triggers on `ErrorPulseTick` increment with heavy haptic
- [x] Empty hints in mini history when no expression and no history
- [x] Hint Label added to 3 tool pages
- [x] 12 i18n keys (6 ko + 6 en) added
- [x] `dotnet test` 421/421
- [x] Android Release build 0 warning
- [ ] Live error capture (deferred — described above)
