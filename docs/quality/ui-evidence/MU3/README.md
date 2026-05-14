# MU3 Evidence — Landscape Polish + Rotation Stress

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)
APK: `android-arm64/com.seongji.retroscicalc-Signed.apk` (Release, post-MU3)
Theme: Casio Green

## Why MU3 was short

Plan items 3.1 (= vertical 2-row), 3.2 (mini history line spacing) and 3.3
(LCD status indicator strip) were all delivered earlier in MU1/MU2 and verified
by their respective evidence captures. MU3 contains only the residual:

- a regression fix for the Android `Entry` Material underline that bled
  through the LCD glass; and
- explicit rotation stress validation that the keypad reflow + status strip
  survive 10 portrait/landscape flips.

## Visual fix — Android Entry underline

`MauiProgram.cs` `EntryHandler.Mapper` now also clears the platform
`EditText.Background` to transparent for the `ExpressionEntry`. The previous
captures (MU1/MU2) show a faint orange horizontal bar under the empty expression
area — that was the Material focus/idle underline drawing through the LCD glass
brush. Post-MU3 captures show the LCD interior clean.

## Captures

| File | Orientation | Notes |
|---|---|---|
| `main-portrait-casio.png` | Portrait | LCD interior fully clean — no Entry underline. Status strip + `=` vertical pill intact. |
| `main-landscape-casio.png` | Landscape | LCD on left, status strip (DEG + ☰) visible at top, mini history readable, `=` vertical pill on right. |

## Rotation stress test

10 `user_rotation` flips with 700ms settle between each:

```
rot=1 rot=0 rot=1 rot=0 rot=1 rot=0 rot=1 rot=0 rot=1 rot=0
```

`adb logcat -d *:E` filtered for `FATAL | XamlParseException |
ObjectDisposedException | InvalidOperationException | AndroidRuntime |
com.seongji.retroscicalc` after the run returned **zero matching lines**. The
VSM `Orientation` group handles every transition without ViewModel or
Resource crashes.

## Exit gate check

- [x] `=` key visually vertical 2-row in both orientations
- [x] LCD status strip (DEG / M when set / ☰) visible in both orientations
- [x] LCD interior free of Entry underline artifact
- [x] 10× rotation: 0 fatal exceptions in our package
- [x] `dotnet test` 421/421
- [x] Android Debug + Release builds, 0 warning
