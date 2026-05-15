# Theme Normalization + LCD Divider + Mini-history Readability

Captured: 2026-05-15 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)

Closes 3 issues raised after the prior MU0-MU7 + DSEG7 work:

## ① LCD divider line restored

A horizontal `BoxView` divider (height 1dp, color `DisplayDivider`, 0.55 opacity) is now placed between the expression Entry (Grid row 2) and the result Label (Grid row 4) in `MainPage.xaml`. The Entry's native Material underline (hidden in MU3 to remove a glitch) was visually serving as that divider; this restores the line as an explicit element so the LCD reads "above the bar is the expression, below is the result" again.

Visible in every capture in this folder.

## ② Mini history readability

`TextColor` switched from `DisplayMutedText` to `DisplayText` with `Opacity=0.65`, font size raised from 15 to 16. The mini-history text now renders with stronger contrast against the LCD glass background while still reading as "secondary" relative to the current expression and result.

## ③ Cross-theme texture normalization

The biggest visible change. Each theme now defines all 11 surface brushes as **`LinearGradientBrush` with identical structure**:
- direction: `StartPoint=(0,0) EndPoint=(1,1)`
- 3 stops at offsets `0.00 / 0.55 / 1.00`
- light stop = `mid + (255 − mid) × 0.18` per channel
- dark stop  = `mid × 0.78` per channel

Surfaces normalized:
- Case: `CasioOuterShellBrush`, `CasioInnerShellBrush`
- LCD: `CasioDisplayGlassBrush`
- History sheet: `CasioHistorySheetBrush`
- Keys: `CasioNumberKeyBrush`, `CasioFunctionKeyBrush`, `CasioToolbarKeyBrush`, `CasioScientificKeyBrush`, `CasioOperatorKeyBrush`, `CasioAccentKeyBrush`, `CasioEqualKeyBrush`

Before this change, Casio Green used `LinearGradientBrush` for key brushes while Pure Dark, Solar Light, and Sepia used `SolidColorBrush` — that's why "color change" themes felt like "different model" themes.

After: same iPhone-color-edition feeling — same finish/polish across all 4, only the base color hue differs.

## Captures

| File | Theme | Notes |
|---|---|---|
| `main-casiogreen.png` | Casio Green | Reference texture, with `789×69 = 54,441` calculation. Divider line visible above the result. |
| `main-puredark.png` | Pure Dark | Same texture grammar (light top-left → dark bottom-right), dark base. Note number-key gradient is now visible — previously was flat. |
| `main-solarlight.png` | Solar Light | Warm cream + gold, same gradient pattern. |
| `main-sepia.png` | Sepia | Brown/tan, same gradient pattern. |
| `main-casiogreen-after.png` | Casio Green (return) | Theme switching is round-trippable. |
| `main-after-clear-with-history.png` | Pure Dark | AC pressed after the calc; mini-history now contains the past entry (refresh may need an additional moment). |

## Comma vs. decimal point (DSEG7 rendering note)

DSEG7Classic-Bold renders `,` as a small mark below the baseline that looks similar to `.` — this is intentional vintage 7-segment behavior. In `54,441` the rendering is still clearly readable as a 5-digit number with a thousands separator; users familiar with classic Casio LCD calculators will recognize it. If desired, future work could either swap the result-line font to monospace for any value containing `,` or pre-process the number-format to use a thin space instead.

## Verification

- `dotnet test` 421/421 pass.
- Android Release build 0 warning.
- Theme picker round-trip works (4 themes captured then return to Casio Green).
