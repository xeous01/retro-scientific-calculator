# MU2 Evidence — Keypad Renewal

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: `android-arm64/com.seongji.retroscicalc-Signed.apk` (Release, post-MU2)
Theme: Casio Green

## Captures

| File | Orientation | Notes |
|---|---|---|
| `main-portrait-casio.png` | Portrait | `=` is now a **vertical 2-row tall pill** at right (Casio signature). Bottom row reads `0 . +` then `=` continues. KeyCornerRadius=12. |
| `main-landscape-casio.png` | Landscape | Same `=` vertical pill on the right of the keypad. Number/operator color contrast intact across both orientations. |

## Before vs after

| Element | Pre-MU2 (MU1) | MU2 |
|---|---|---|
| `=` cell | Row 5 Col 3 single cell | Row 4-5 Col 3 (RowSpan=2) tall pill |
| `+` cell | Row 4 Col 3 | Row 5 Col 2 |
| `0` cell | Row 5 Col 0-1 (ColSpan=2, wide) | Row 5 Col 0 (single) |
| `.` cell | Row 5 Col 2 | Row 5 Col 1 |
| Key corner radius | hardcoded 8 / 14 | `KeyCornerRadius` token = 12 (large 18) |
| Key font sizes | hardcoded literals | All read from Typography tokens |
| Key shadow | Offset 0,2 Radius 2 Opacity 0.28 | Offset 0,3 Radius 3 Opacity 0.32 (deeper bevel) |
| Pressed VSM | Scale 0.985, Opacity 0.96 | Scale 0.97, Opacity 0.92 (clearer feedback) |
| Theme key cleanup | 4 superseded color keys present | Removed `EqualKey`, `CasioOuterShadow`, `CasioDisplayShadow`, `CasioHistorySheetShadow` from all 4 theme files |

## Tradeoff recorded

The `0` key lost its double-width to free the bottom row column for `+` so that
`=` could span vertically. Casio-signature ergonomics over `0`-typing ergonomics
is the deliberate choice — `0` is still 48dp tall (touch target safe).

## Exit gate check

- [x] `=` key visually a vertical 2-row pill on portrait and landscape
- [x] Number/operator/action color contrast intact in 4-theme key brushes
  (verified at the resource level — every Casio*KeyBrush is defined in all 4
  themes; visual capture for the other 3 themes deferred to MU7 final matrix)
- [x] All key fonts/sizes route through Typography token dictionary
- [x] Superseded color keys removed from 4 theme files
- [x] `dotnet test` 421/421
- [x] Android Debug + Release builds 0 warning
- [x] APK installs and launches without regression
