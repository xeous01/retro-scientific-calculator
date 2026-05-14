# 4-Theme Capture Matrix

Captured: 2026-05-15 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: post-MU7 + DSEG7 font (cumulative through `feat/ui-emulator-evidence`)

Closes the "deferred to physical device" gate from MU7-final by driving the AVD via `adb shell input tap` with precise coordinates obtained from `uiautomator dump`. Earlier session notes claiming this was "brittle" were premature — exact bounds make this routine.

## Captures

| File | Theme | Visual notes |
|---|---|---|
| `main-casiogreen.png` | Casio Green | Cream case, soft gray-green LCD, blue toolbar buttons. Default. |
| `main-puredark.png` | Pure Dark | Charcoal case + keypad, light olive LCD glass, white digits, orange `=` still pops. |
| `main-solarlight.png` | Solar Light | Warm cream gradient case, olive operator column, paper-light feel. |
| `main-sepia.png` | Sepia | Tan/brown case + keys, muted bronze operators, vintage notebook feel. |

## Cross-theme invariants verified visually

All 4 themes render:
- The 7-segment DSEG `0` digit on the LCD result line (font is theme-independent, color is `DisplayText`).
- The `=` vertical 2-row pill in the theme's accent orange (`CasioEqualKeyBrush`).
- The status strip with `DEG` indicator and `☰` open-history icon at the top of the LCD.
- The `AC` accent key in red-orange (`CasioAccentKeyBrush`).
- Number / operator color split (numbers lighter, operators darker per theme).
- Toolbar chips (`SCI / DEG / HIST / MEMO / SET`) in their theme-tinted color.

## Method

1. `uiautomator dump /sdcard/ui.xml` while on the Settings page.
2. Extract `Settings_ThemePicker` bounds with a regex over the XML.
3. Compute center coordinates (x: average of l/r, y: average of t/b).
4. For each theme in `[PureDark, SolarLight, Sepia, CasioGreen]`:
   - Tap picker center → wait 800ms for dialog
   - Tap option center → wait 800ms for dialog close + theme apply
   - `KEYCODE_BACK` to leave settings → wait 2s for nav animation
   - `screencap -p` + `adb pull`
   - Re-open Settings via `Toolbar_Set` bounds for the next iteration

Total wall-clock time: about 90 seconds for 4 captures.

## Theme color drift check

The plan's MU2 README expected each theme to define every `Casio*KeyBrush` and the `DangerText` / `Graph*` resource keys. Visual confirmation here is consistent with what the resource-key matrix at `docs/quality/ui-token-usage.md` recorded — there is no theme that silently falls through to default colors.
