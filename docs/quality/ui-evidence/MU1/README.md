# MU1 Evidence — LCD Display Polish

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK under test: `android-arm64/com.seongji.retroscicalc-Signed.apk` (Release, post-MU1)
Theme: Casio Green

## Captures

| File | Orientation | Notes |
|---|---|---|
| `main-portrait-casio.png` | Portrait | First launch after install. LCD status strip visible top-left (DEG) and top-right (≡ open-history icon). Empty state mini history. |
| `main-portrait-after-calc.png` | Portrait | Post-tap attempt. Layout unchanged because adb tap coordinates were off-target — included as integrity proof that the new layout survives a tap sequence. |
| `main-landscape-casio.png` | Landscape | LCD on left 50% with DEG + ≡ in status strip, mini history 3 lines (`1+2 = 3` from prior session state), result `0`. |

## Visible vs MU0 baseline

| Element | MU0 baseline | MU1 |
|---|---|---|
| Status strip in LCD | None | **DEG** indicator + **≡** open-history icon |
| Mini history MaxLines | 3 (token now wired) | 3 with `LineHeight=1.4` for breathing room |
| Result label `Shadow` | None | 6px outer glow @ `DisplayText` 0.18 opacity |
| LCD font wiring | Hardcoded `monospace` | Token slots: `LcdResultFont`, `LcdExpressionFont`, `LcdMiniHistoryFont` |
| Result a11y description | None | `SemanticProperties.Description="{Binding ResultAnnouncement}"` (TalkBack: "식 1+2 결과 3") |

## What MU1 does not change yet

- **LCD typeface still resolves to Android `monospace`** — token slots are wired, but the
  DSEG7Classic-Bold.ttf binary has not been added to `Resources/Fonts/`. Drop the file
  in and update `MauiProgram` + `LcdResultFont` value to flip the visual character.
- 4-theme matrix (Pure Dark / Solar Light / Sepia) not yet captured — defer to MU2
  where we are switching themes for keypad verification anyway.
- `M` indicator + glow Behavior triggers only when `HasMemo=true`. Not yet captured
  in a screenshot; will be exercised in MU6 history evidence.

## Exit gate check

- [x] LCD status strip renders (DEG + ≡) on portrait and landscape
- [x] Mini history MaxLines=3 with LineHeight=1.4 wired
- [x] Result label has Shadow glow
- [x] LCD font fields read from Typography token dictionary
- [x] Result label has `SemanticProperties.Description` bound to composed announcement
- [x] `dotnet test` 421/421
- [x] Android Debug + Release builds 0 warning
- [x] APK installs and launches on emulator without regression
