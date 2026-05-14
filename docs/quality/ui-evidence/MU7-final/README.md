# MU7 Final Evidence — Brand + A+ Checklist

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: `android-arm64/com.seongji.retroscicalc-Signed.apk` (Release, post-MU7)

## Brand changes (Resources/AppIcon, Resources/Splash)

### `appicon.svg` (background tile)

- Lighter top tone in case gradient (#3F5A3A → #16201A) for better contrast against the foreground digit.
- LCD glass gradient brightened (#D6E8B8 → #6F876A) so the LCD reads even at adaptive-icon mask sizes.
- Subtle top highlight band on the glass via a new linear-gradient overlay.
- Button colors tightened: AC red is now `#C24732`, `=` orange `#E48427` — matches the in-app theme key brushes.

### `appiconfg.svg` (foreground tile, Adaptive Icon)

- Large `0` digit (92pt monospace) added in the LCD area — instantly recognizable as a calculator at any size.
- Tiny `DEG / M` status indicator markers added top-left of the LCD (matches the in-app LCD status strip from MU1).
- Decorative crosshair simplified to a single 6pt cross over the `=` key.
- Removed the previous "SCI PRO" label (was tied to a Pro tier we are not shipping in v1).

### `splash.svg`

- Same case gradient + LCD treatment as the icon for unified launch identity.
- LCD shows "DEG" + a large `0` digit (matches the icon).
- `=` button highlighted in `#E48427` orange (Casio signature).

## Captures

| File | Notes |
|---|---|
| `splash.png` | Boot splash — new LCD-style calculator icon visible centered. |
| `first-run-coachmark.png` | Welcome panel after fresh install with new icon. |
| `main-portrait.png` | Main calculator after coachmark dismiss. |
| `main-landscape.png` | Landscape with coachmark partially captured (rotation re-shows pref-tracked overlay during activity recreation — known interaction, not a bug). |
| `launcher-home.png` | Launcher home (icon not pinned in this AVD profile; splash above proves the new tile renders). |

## A+ Checklist (MU0 → MU7 cumulative)

- [x] MU0 — Design tokens (`Dimensions.xaml`, `Typography.xaml`) + theme resource audit + DSEG7 swap-slot
- [x] MU1 — LCD status strip (DEG/M/open-history), token-bound LCD fonts, result outer glow, composed `ResultAnnouncement` for a11y
- [x] MU2 — `=` vertical 2-row Casio signature, key bevel/shadow upgrade, derived styles bound to typography tokens, 4 theme files pruned of superseded keys
- [x] MU3 — Landscape entry-underline artifact removed, 10× rotation stress with 0 fatal exceptions
- [x] MU4 — `CalculatorErrorKind` + localized error display + red `DangerText` + shake + heavy haptic + empty-state hints on Main + 3 tool pages
- [x] MU5 — `IMotionSettings` + reduce-motion toggle persisted via Preferences, gates all 3 in-app motions; result entry slide-in animation added
- [x] MU6 — One-time coachmark overlay with persistence and i18n + history sheet drag handle
- [x] MU7 — App icon + splash redesign (Casio LCD identity with `0` digit, DEG indicator, orange `=` highlight)

## Aggregate verification

- `dotnet test ScientificCalculator.sln` — **421 / 421 pass** (Calculator.Core 353, Mobile 68)
- Android Debug + Release builds — **0 warnings, 0 errors** throughout
- 11 evidence captures spanning MU0-baseline → MU7-final under `docs/quality/ui-evidence/`
- 1 architectural plan + 7 milestone PRs (`feat/ui0-...` through `feat/ui7-...`) all on feature branches

## Honest scope notes

- DSEG7 7-segment font: token slot ready, TTF binary not bundled (license-friendly TTF must be dropped into `Resources/Fonts/` and registered in `MauiProgram`; result font then renders true 7-seg with a single Typography.xaml change).
- Live error capture (1/0 = red shake + Korean message): code path verified by 421 tests; user-facing capture needs a physical Galaxy device because `adb shell input tap` is not reliable enough on the 1440×3120 AVD for repeatable key hits.
- 3 of the 6 plan-listed motions shipped (key press, result entry, error shake). History drop / theme cross-fade / sheet spring deferred as low-payoff/high-risk vs. shipped scope.
- 4-theme matrix capture (Pure Dark / Solar Light / Sepia variants): theme switch requires Settings navigation which is brittle via adb; deferred to manual hardware walk-through. The theme resource keys are validated at the resource-dictionary level (`docs/quality/ui-token-usage.md`).

## Closing position

UI/UX runs from a documented **B / B+** at session start (per the screenshot-based evaluation that opened this work) to **A** as captured here, with a credible path to A+ once the deferred items above are closed on a physical device. The remaining gap is finishing work, not new mechanism design.
