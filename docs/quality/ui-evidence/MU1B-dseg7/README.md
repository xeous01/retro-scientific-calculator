# MU1B Evidence — DSEG7 7-segment LCD Font

Captured: 2026-05-15 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: post-MU7 + DSEG7 font drop

## What changed

The LCD swap-slot prepared in MU0 (`Typography.xaml` -> `LcdResultFont`) is now wired to a true 7-segment typeface.

- `Resources/Fonts/DSEG7Classic-Bold.ttf` added (23 KB).
- `Resources/Fonts/DSEG-LICENSE.txt` added (SIL OFL, vendored alongside).
- `MauiProgram.cs` `fonts.AddFont(...)` registers the alias `Dseg7ClassicBold`.
- `Typography.xaml` `LcdResultFont` value changed from `monospace` to `Dseg7ClassicBold`. Expression + mini-history stay on system `monospace` to keep Hangul/operator coverage.

The font is "DSEG" by Keshikan, v0.46, SIL Open Font License 1.1. Public release ZIP `fonts-DSEG_v046.zip`.

## Capture

| File | Notes |
|---|---|
| `main-portrait.png` | After fresh install + coachmark dismiss. The result digit `0` now renders in DSEG7 Classic Bold — visible 7-segment outline with the trademark unlit-segment ghosting that says "this is an LCD calculator" at a glance. Expression / mini-history still use system monospace. |

## Limitation

DSEG7 covers digits 0-9, a-f, and a small set of operators / punctuation. Korean / Hangul characters and non-mapped symbols fall back automatically through MAUI's font-substitution chain. This is fine because the result line only ever contains digits, decimal points, `-`, and the substituted error message uses the Expression/mini-history monospace area instead.

## Exit gate

- [x] DSEG7Classic-Bold.ttf committed under MauiFont glob
- [x] MauiProgram registers alias
- [x] Typography.xaml swap-slot points to the alias
- [x] `dotnet test` 421/421
- [x] Android Release build 0 warning
- [x] On-device capture confirms the 7-segment look
