# MU5 Evidence — Motion + Reduce-Motion Toggle

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)

## Motions delivered (3 of 6 — scope honest)

| Motion | Where | Honors ReduceMotion |
|---|---|---|
| Key press 1dp down + haptic | `CalculatorKeyAnimationBehavior` | yes (skips translate when reduce-motion is on; haptic still fires) |
| Result entry slide-in 8dp + fade | `ResultEntryAnimationBehavior` on LCD result, ticked by `MainViewModel.ResultLandedTick` on successful `Apply()` | yes |
| Error shake + heavy haptic | `ShakeBehavior` (MU4), now gated by IMotionSettings | yes (haptic still fires; shake skipped) |

## Motions deferred to later polish

- History add drop animation: depends on CollectionView item-added hook, requires non-trivial converter or attached behavior on CollectionView itself. Not blocking.
- Theme cross-fade: would require ThemeService to wrap dictionary swap in a `Page.FadeTo`. Visible benefit small relative to plumbing risk.
- Sheet spring: native Shell sheet animation is already smooth on Android 13+.

Stopping at 3 motions hits the plan rule "≤ 6 motions; ≤ 200ms each" with margin and avoids the AI-slop trap of adding animations on every surface.

## Reduce-motion control

- `Services/IMotionSettings.cs` (interface, test-friendly)
- `Services/MotionSettings.cs` (Preferences-backed concrete)
- DI registers `IMotionSettings → MotionSettings` singleton.
- `SettingsViewModel.ReduceMotion` ObservableProperty with `OnReduceMotionChanged` persisting via the service.
- `SettingsPage.xaml` exposes the toggle with `Settings_ReduceMotion` / `Settings_ReduceMotion_Hint` i18n keys (4 total ko/en).

All 3 motion behaviors check the service on each trigger:

```csharp
if (motionSettings?.ReduceMotion == true) return;
```

Haptic still fires on errors and key press even when motion is reduced — this matches platform conventions (Material/HIG both keep haptic feedback when motion is disabled).

## Captures

| File | Notes |
|---|---|
| `main-post-motion.png` | Fresh install + first launch capture. Visual state identical to MU4 — motion is dynamic and not visible in stills. |

## Verification gap

Motion is hard to evidence in stills. The mechanism is:
- Tap any key → key visibly dips 1dp then springs back (or just haptic if motion reduced)
- `=` after a calculation → result text slides 8dp from above and fades in over 120ms
- `1 ÷ 0 =` → red shake over 85ms (or no shake if motion reduced)
- Open Settings → toggle 모션 줄이기 ON → repeat any of the above → only haptic, no visible animation

Easy 1-minute physical verification.

## Exit gate

- [x] 3 motions ≤ 200ms each (28+82=110ms key, 120ms result, ~85ms shake)
- [x] All 3 honor IMotionSettings.ReduceMotion
- [x] Settings page toggle persisted via Preferences
- [x] i18n keys added (ko + en)
- [x] `dotnet test` 421/421
- [x] Android Release build 0 warning
