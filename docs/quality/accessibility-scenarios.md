# Accessibility Scenarios

Date: 2026-05-14
Target: Android emulator `emulator-5554`, package `com.seongji.retroscicalc`
Build: Release Android ARM64 APK

## Scope

TalkBack automation was verified through Android UIAutomator accessibility nodes: visible text, focusable controls, and `content-desc` values. The emulator has `com.google.android.marvin.talkback` installed; exact spoken audio is not captured by adb, so the pass criteria here are the semantic nodes TalkBack reads.

## Scenarios

| # | Scenario | Evidence | Result |
|---|---|---|---|
| 1 | Start app, calculate `1+2=3` | Main page exposed `Key_1`, `Key_Plus`, `Key_2`, `Key_Equals`; display showed expression `1+2` and result `3`. Key descriptions were Korean, for example `일`, `더하기`, `이`, `같음`. | Pass |
| 2 | Rotate landscape and calculate path remains usable | UIAutomator hierarchy reported `rotation="1"`; calculator display, toolbar, and all key controls remained visible and focusable. | Pass |
| 3 | Expand history and read first item / memo entry path | `Toolbar_Hist` and `Toolbar_Memo` are focusable; history preview exposed prior `1+2 = 3` items as readable text. | Pass |
| 4 | Settings, theme control, return path | Settings page exposed title `설정`, `Settings_ThemePicker`, and readable current theme text such as `계산기 테마 선택, 퓨어 다크`; back/up control exposed `위로 이동`. | Pass |
| 5 | Unit conversion `m` path | Unit page exposed `단위 변환`, `Units_CategoryPicker`, `Units_FromPicker` as `미터 (m)`, result `100`, favorite/recent rows, and descriptions such as `단위 변환 실행`. | Pass |
| 6 | Statistics input and result table | Stats page exposed `Stats_ValuesEditor`, `Stats_CalculateButton`, and result rows with semantic descriptions including `개수 5`, `합계 15`, `평균 3`, `중앙값 3`. | Pass |
| 7 | Graph function, canvas, PNG share | Graph page exposed function entries `sin(x)`, `cos(x)`, toggles, `Graph_Canvas` description `1개 함수 그래프...`, and `Graph_ShareButton`; tapping PNG share opened Android resolver with `Sharing image`. | Pass |

## Font Scaling

System font scales checked:

- `font_scale=1.5`, portrait: main calculator controls and key descriptions remained visible.
- `font_scale=2.0`, landscape: display, toolbar, and full keypad remained visible; UIAutomator reported `rotation="1"` and focusable controls across the keypad.

No overlapping or inaccessible primary controls were found in the checked paths.
