# Galaxy 30-min Hardware Scenario Sheet

Use this sheet on a physical Samsung Galaxy device (preferred: arm64-v8a, Android 13+).
Install the signed ARM64 APK at
`src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk`.

M7 closure notes:

- The graph page now disposes its ViewModel when leaving the page, including
  theme-event and redraw-event unsubscription.
- Graph series colors are theme resources (`GraphSeries1`..`GraphSeries4`);
  verify each theme changes grid, legend, and curve colors together.
- Android launcher label is localized through `@string/app_name`:
  English `Retro Scientific Calculator`, Korean `레트로 공학용 계산기`.

## Test session info

- Device model: ________________
- Android version: ____________
- One UI version: _____________
- APK SHA-256: ________________
- Test start: ____ : ____  Test end: ____ : ____  (target ≥ 30 min)
- Tester: _____________________

## 1. Cold start ( target < 1.5 s )

- [ ] First launch after install: __________ ms (subjective / stopwatch)
- [ ] Second launch (warm): __________ ms
- [ ] No crash dialog or ANR.

## 2. Basic calculation flow

- [ ] `1000+2` shows live preview `= 1,002` before equals.
- [ ] Adding `+(` after `1000+2` keeps `= 1,002` (does not fall back to `0`).
- [ ] `√(2)` → result `1.4142135…`.
- [ ] `sin(30)` in DEG mode → `0.5` exact.
- [ ] `1/0` → "0으로 나눌 수 없습니다" (Korean error message).

## 3. History + memo

- [ ] Mini history shows last 3 entries on the LCD.
- [ ] Tapping HIST opens the full history sheet.
- [ ] Edit the memo (✎) on an entry, reopen sheet — memo persists.
- [ ] Delete (✕) a single entry — only that entry vanishes.
- [ ] CLEAR confirms then empties history; relaunch app — still empty.

## 4. Unit conversion

- [ ] Open Units page. Korean unit labels show ("미터 (m)", "평", ...).
- [ ] Convert `1` `mi` → `km`: result is `1.609344`.
- [ ] Convert `1` `평` → `m²`: result ≈ `3.3057851`.
- [ ] Convert `100` `°F` → `°C`: result ≈ `37.7777`.
- [ ] Pin a favorite pair, restart app, pair is still pinned.

## 5. Statistics

- [ ] One-variable: paste `1 2 3 4 5`. Mean=3, Median=3, StdDev≈1.414.
- [ ] One-variable: 13 metric rows visible (Count..Kurtosis).
- [ ] Two-variable: `1,2` `2,4` `3,6` `4,8` `5,10` → Slope=2, R²=1.
- [ ] Copy results → paste into a notepad app, content matches.

## 6. Graph

- [ ] Open Graph. Default sin(x), cos(x) range -10..10 renders curves.
- [ ] Pinch-zoom outwards — X/Y range widens, grid tick numbers update.
- [ ] Pan — viewport shifts, no flicker.
- [ ] Enable second function (cos(x)), legend top-right shows BOTH rows.
- [ ] Function `tan(x)` does NOT connect across the discontinuities at ±π/2.
- [ ] Share PNG → image renders in target app (Gallery / KakaoTalk).

## 7. Theme + language

- [ ] Settings → switch theme Casio Green → Pure Dark → Solar Light → Sepia.
   For each: main page, history sheet, unit page, stats page, graph page all
   change color, including graph curve colors and legend. Capture one screenshot
   per theme.
- [ ] Switch system language Korean ↔ English. All labels (toolbar buttons,
   settings, units, errors) follow.
- [ ] Confirm the launcher/app switcher label is `레트로 공학용 계산기` when
   Android is set to Korean and `Retro Scientific Calculator` when set to English.

## 8. Rotation + accessibility

- [ ] Rotate 10× — no flicker, no crash, keypad re-layouts smoothly.
- [ ] Enable TalkBack. Tap `1`, `+`, `2`, `=`. Hear "1, plus, 2, equals 3" or
   the Korean equivalent.
- [ ] Bump system font size to 200%. No keypad clipping, equals key still
   tappable.

## 9. Background / lifecycle

- [ ] Press Home mid-calculation, return — expression and live preview restored.
- [ ] Kill from Recents, relaunch — last history is restored.

## 10. Crash log

- [ ] Force a crash (only with a debug build; otherwise skip): `adb shell am
   start --es forceCrashLog true -n com.seongji.retroscicalc/...MainActivity`.
- [ ] Relaunch → `Android.Util.Log` (logcat) shows `Crash log present: …/files/crash.log`.

## Findings

- Working as expected: ___________________________________________
- Issues observed:    ___________________________________________
- Screenshots saved to: ________________________________________

## Sign-off

Tester: ______________________ Date: __________
