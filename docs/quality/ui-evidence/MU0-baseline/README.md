# MU0 Baseline Captures

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro AVD, API 35, x86_64)
Build under test: APK already-installed `com.seongji.retroscicalc` (pre-MU0; MU0 only adds token dictionaries that do not change rendering yet)
Theme: Casio Green (active default)

| File | Orientation | Notes |
|---|---|---|
| `main-portrait-casio.png` | Portrait | Main page with mini history + live preview + `= 98` result. Toolbar Korean. |
| `main-landscape-casio.png` | Landscape | LCD left / keypad right; function row visible without Sci toggle. |

## Pre-MU1 visual state recorded

- LCD result font: Android system `monospace` (not 7-segment)
- `=` key: 1-cell size (no Casio-signature vertical 2-row stretch)
- LCD status indicator strip (DEG/M/haptic): not present inside the LCD
- Toolbar: `SCI / DEG / 기록 / 메모 / 설정` (Korean labels active)
- Key bevel: gradient brushes (`CasioNumberKeyBrush`, `CasioOperatorKeyBrush`) applied
- Color contrast: number keys cream, operator keys gray — already visibly distinct

## Captures deferred

- Other 3 themes (Pure Dark / Solar Light / Sepia): theme switch requires in-app
  Settings navigation which is brittle via `adb shell input tap`. Will be captured
  during MU1 where we are already in the app for verification.
- Tools pages (Statistics / Graph / UnitConverter): same reasoning.
- Empty state, error state: requires specific input sequences; deferred to MU4/MU6.

The MU0 token dictionaries (`Dimensions.xaml`, `Typography.xaml`) only add resource
keys that are not yet consumed by any view, so visual output is intentionally
identical to the pre-MU0 build. MU0 is infrastructure-only.
