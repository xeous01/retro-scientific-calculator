---
name: android-ui-visual-qa
description: Use when reviewing Android calculator screenshots, matrix captures, UI fit, LCD clipping, button sizing, or claims that captured UI is OK/problem-free.
---

# Android UI Visual QA

## Core Rule

Never call an Android UI capture "OK" from the screenshot alone. First read the matrix numeric gates:

- `docs/quality/ui-evidence/<date>/android-device-matrix-analysis.json`
- `docs/quality/ui-evidence/<date>/android-device-matrix-analysis.md`
- related `*.meta.json` and `*-uidump.xml` when a row is unclear

The numeric verdict is a floor. A human/LLM visual pass may raise severity, but must not downgrade `FAIL` or `WARN` to OK.

`Overall: PASS` from the matrix analyzer means only "the implemented numeric gates passed." It is not final visual approval. Final approval of Android layout requires both numeric gates and original-resolution PNG inspection.

When discussing calculator UI parts, use `docs/agents/ui-layout-terminology.md` as the shared terminology source. Clarify vague Korean words such as `테두리`, `LCD`, `간격`, and `버튼` into terms like `Outer shell stroke`, `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, and `Column gap` before judging or proposing a change.

## Pixel Diff Rule (같은 환경/해상도 한정)

두 PNG가 "동일/픽셀 동일/no-op/identical/same"이라고 주장하기 전에 반드시 `scripts/agent-loop/Compare-PngPair.ps1`을 돌려 JSON 결과를 보고에 포함한다. 눈으로 훑은 결과만으로 "동일" 단어를 쓰면 안 된다.

이 도구는 **같은 디바이스/같은 해상도** 두 캡처에만 의미가 있다 (예: 같은 AVD에서 코드 수정 전/후, baseline 갱신 전 무변경 확인). **해상도가 다른 두 캡처(기종 간 비교)에는 쓰지 않는다** — 즉시 `method=dim`으로 무효 처리된다.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Compare-PngPair.ps1 `
  -Left  <baseline.png> `
  -Right <current.png>
```

결과 규칙:

- `equal=true, diffPercent=0` → "픽셀 동일" 사용 가능.
- `diffPercent > 0` (어떤 값이든) → "동일/identical/no-op" 금지. 대신 "픽셀 N개 (X%) 다름, 큰 차이는 [요소]에 있음"으로 적는다.
- 해상도 다름 (`method=dim`) → **비교 자체 무효**. 같은 환경에서 다시 캡처하거나, 기종 간 비례 동일성 검증이라면 `baseline-ratio-compare` 스킬을 쓴다.
- 환경 차이(시계, 상태바 아이콘, 카톡 배지)를 무시하고 싶을 때만 `-Tolerance <0~1>` 사용. 사용한 값을 보고에 같이 적는다.

이 룰은 "ViewModel dp 이전이 시각 no-op이다" 같은 단계 주장, baseline 갱신 전 무변경 확인 등 **같은 환경 비교**에만 적용한다.

## Ratio Diff Rule (기종 간 비례 동일성)

S22 Ultra baseline과 다른 기종 current가 같은 디자인의 비례 스케일인지 검증해야 할 때(해상도가 다른 두 캡처)는 `baseline-ratio-compare` 스킬을 쓴다. 픽셀이 아니라 LCD/키/gap의 무차원 비율을 비교한다.

기본 호출은 매트릭스 분석 통합 형태:

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Analyze-AndroidDeviceMatrix.ps1 `
  -EvidenceDir docs\quality\ui-evidence\<날짜> `
  -BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json
```

`-BaselineRatiosPath`를 빠뜨리면 기존 LCD/키/gap dp 게이트만 돌고 비율 편차는 안 검사된다. 전체 사이즈 검증 시에는 항상 함께 넘긴다.

SSIM 같은 픽셀 구조 유사도로 같은 검증을 다시 시도하지 않는다 — 폐기 경위는 `docs/quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md` 참조.

## Protected Behaviors

- LCD result text must not touch or clip against its result area.
- LCD text height over 80% of the result area is at least `WARN`; over 90% is `FAIL`.
- Key overlap (실제로 겹침) is `FAIL`.
- Button label clipping is `FAIL`. Judge label clipping against the visible button body, excluding shadow. If any key label is cut by the button bounds, hidden under another row, pushed outside its body, or unreadably cropped, the capture is `FAIL` even when `A/C gap`, key size, LCD clipping, and overlap numeric gates say `PASS`.
- 2026-05-25 정책: S22 Ultra baseline이 디자인의 단일 진실로 확정되었으므로 Material Design 절대 임계(키 ≥44dp / ≥48dp / 간격 ≥4dp / ≥2dp)는 더 이상 FAIL/WARN 게이트가 아니다. 다른 디바이스는 baseline × ScaleY 비례가 정답이며, 절대 dp 값이 baseline보다 작아도 비례만 맞으면 OK다. 측정값은 리포트에 계속 표시하되 판정에는 쓰지 않는다.
- SCI+ captures must visibly contain scientific keys.
- Galaxy S22 Ultra / `galaxy_s22_ultra_user` / commit `fef64ce` is the immutable baseline shape for portrait, landscape, portrait SCI+, and landscape SCI+.
- Treat protected S22 baseline evidence as read-only, but require S22 current-code comparison captures in all-size QA so the user can see whether current code broke S22.
- Treat S22 current-code captures as a no-op protected gate too. All-size fixes must not move S22 current shell/LCD/buttons/gaps/fonts/strokes/LCD internal y positions away from the protected state. `DisplayGlass.Padding`, `LcdResultLabel.TranslationY`, and `LcdContent` row definitions that keep S22 at `FAIL 0 / WARN 4` are protected values; if a change removes/alters them or makes the S22 subset worse, reject that experiment and restore the protected path. Non-S22 fixes must be applied through S22-excluding conditions and verified in this order: S22 subset first, then one representative failing slug, then full matrix.
- Other supported device sizes must be judged against S22 Ultra using non-uniform `scaleX` and `scaleY` for layout boxes: coordinates, area width/height, padding, and gaps scale.
- Strong A/C gap rule: LCD bounds mean the LCD outer panel/frame, not the inner glass/result text bounds. Button bounds mean the visible button body, excluding shadow. The top frame-to-LCD-outer and bottom last-button-to-frame spaces are `A` gaps and must remain balanced. The gap from the LCD outer panel bottom to the first button-row body top is a `C` gap, like row gaps between button bodies. Row/column gaps must match the S22 baseline scaled by `scaleY`/`scaleX`. These gap checks are numeric gates; do not downgrade them by visual impression alone.
- Box areas may stretch. Calculator rounded outer border thickness, LCD border thickness, button border thickness, divider strokes, calculator/LCD/button corner radius, and shadow offset/radius must scale from the S22 baseline with `scaleUniform = min(scaleX, scaleY)`, not with independent X/Y values. The calculator rounded outer border, LCD border, and button border must each keep equal horizontal and vertical stroke thickness within the same model. The calculator/LCD/button round shape and corner radius must remain isotropic, not elliptical. Text glyph dimensions must not stretch with `scaleX` or `scaleY`; glyph shape remains unwarped.
- The frame band inset between the outer calculator shell and the LCD outer border (shell `Padding`) is border-like and must also scale isotropically with `scaleUniform`, like the strokes. Horizontal inset must equal vertical inset — gate `lcdInsetLeftOverTopInset ≈ 1.0`. Fixed-dp insets look proportionally too thick on small devices; `scaleX`/`scaleY`-independent insets become anisotropic on non-square devices. The LCD glass inner text padding (`DisplayInnerPadding`) is excluded (it is result-text margin, handled separately).
- Font size must scale with the scaled LCD/button/control size. By default, LCD result/expression fonts follow the LCD height ratio, and button/toolbar/scientific key fonts follow their button row height ratio. Text containers, horizontal padding, and available width follow `scaleX`. Glyph shape remains unwarped; never call horizontally stretched text OK. `Lcd_Result` result font must shrink only when the vertical height/result area becomes smaller, not merely because horizontal width is narrow. Width pressure for the result display should be handled by the container/padding/string-display policy, not by reducing result font size. Button/toolbar/scientific key labels may still use width-driven clamp to prevent clipping.
- For `tab_s9_tablet` landscape, LCD expression/input text and `Lcd_Result` may be deliberately larger than the normal S22 proportional scale, but only behind a tablet-landscape-only condition that leaves S22 current unchanged. Keep LCD status strip text such as `DEG`/`M` on a separate scale or clamp from expression/result text; if the original PNG shows the small top-right `DEG` clipped at the bottom, treat it as visual `FAIL` even if the label gate says `PASS`. If changing landscape `LcdContent` row weights makes `lcdResultTopOverLcdHeight` drift by at least 1px or creates `ratio=FAIL`, revert that experiment.
- Do not confuse result font size with result digit vertical position. In user-facing Korean reports, treat `lcdInkHeightRatio` only as an internal "결과 숫자 크기 보조값"; do not use "점유율" or "글자 영역 안에서 차지함" in representative symptoms or conclusions. Only report that result digits are larger/smaller when the analyzer or agent has compared the baseline PNG and current PNG using the same string or same digit shapes and actual visible digit pixel height. If that measurement is absent, do not make a size claim; classify the symptom as LCD horizontal divider/result digit position instead.
- Detect `LcdDivider` as the inner horizontal rule immediately above the result digits, not merely the widest thin line inside the LCD. In Korean user-facing reports, call it "LCD 가로바". Some captures contain multiple thin LCD-internal lines, including full-width mini-history/container lines. Prefer the candidate above the result digit area that aligns with the result digit area's left/right bounds and is closest to the result digit area top. If XML metrics disagree with the visibly drawn LCD horizontal divider in the PNG, treat it as a divider-candidate selection bug and remeasure.
- LCD internal y-position checks use 1px as the minimum unit. For the LCD horizontal divider, result digit top/bottom/center, mini history row, and LCD internal row boundaries, compare the current position to the S22 baseline-scaled target on a 1px grid. In Korean user-facing reports, call these "LCD 가로바", "결과 숫자 상단/하단/중심", and "미니 히스토리 위치". If moving 1px toward the baseline reduces error, the capture is not visually PASS even when a wider tolerance says PASS. If moving 1px in the opposite direction increases error and the current/previous integer position is already the closest candidate, stop moving; that is the nearest pixel position.
- Do not confuse result text vertical padding with visible LCD glass padding. Analyzer values such as `lcdMinInkPaddingDp`, `resultBoundsInkPaddingDp`, or `lcd=FAIL(boundsInkPad=0)` must be translated in user-facing Korean reports as "결과 글자 영역 안쪽 여백". It means the space between the result digit strokes and the top/bottom edge of the result text area, not the physical LCD glass bottom margin. Do not put internal labels such as `resultTextPad`, `boundsInkPad`, `bounds`, `metric`, or `drift` in representative symptom text; use them only in detailed tables or parentheses when needed. If the original PNG shows visible LCD glass under the result digits, do not report "LCD bottom padding is 0" or "digits touch the LCD bottom." Classify it as tight result text area or baseline y-position drift, and explain it with the LCD horizontal divider and result digit top/bottom/center values.
- Font scaling must still fit inside the visible control body. A font-size rule that makes Fold/Tablet button text clip vertically is wrong; clamp by both height and width before approval. Large-screen captures are not allowed to pass with oversized toolbar/memory/numeric labels.
- In landscape, every non-`=` button within the same capture must have the same vertical height. This includes `SCI/DEG/HIST/MEMO/SET`, memory keys, function keys, numeric keys, and operators. Model-to-model height differences are allowed.
- Only use text inverse `ScaleX = 1 / parentScaleX` as a temporary second-stage correction when a parent render transform cannot yet be removed; do not recommend global text `ScaleX > 1`.
- Do not recommend uniform scaling, letterboxing, or S22 Ultra baseline edits when the user is working on Android all-size support.
- Z Flip cover is unsupported and should be reported as `unsupported_by_policy`, not failed. Z Fold outer/inner support portrait only; Z Fold landscape is unsupported. Fold/Tablet must never show calculator+history split.

## Review Language

If any numeric gate is `FAIL`, the overall capture is `FAIL`.
If any numeric gate is `WARN` and none are `FAIL`, the capture is at best `WARN`.
Do not write "문제없음", "OK", "통과", or "good" for a capture with `WARN`/`FAIL`. State the exact gate and the visible symptom.

## 보고 무결성 (Reporting Integrity)

2026-05-30 사건: classic_16x9 캡처를 "5종 모두 클리핑 없음/비례 OK/양호"로 보고했으나 실제 `lcd` 클리핑 게이트가 FAIL(결과 텍스트 패딩 0dp)이었다. 원인은 ① `ratioDeviations`만 뽑는 즉석 추출로 `lcd` 등 별도 게이트를 통째로 누락, ② "miniHistory PASS" + 스크린샷만 보고 "양호"로 일반화. 재발 방지 하드 룰:

- **전체 verdict 인용 의무**: 캡처 판정은 analyzer의 캡처별 **전체 게이트 한 줄**을 인용한다 — `Analyze-AndroidDeviceMatrix.ps1`이 콘솔에 출력하는 `slug mode orient OVERALL | non-PASS: lcd=..., gaps=..., ratio=...[...]` 줄(전부 보려면 그대로, non-PASS만 보려면 `-FailuresOnly`), 또는 `analysis.md`의 해당 행.
- **부분 추출 금지**: `ratioDeviations`만 뽑거나 일부 게이트만 보는 즉석 jq/py/Select 필터로 판정을 만들지 않는다. 즉석 추출이 불가피하면 반드시 `overall` + **7개 게이트 전부**(lcd, buttons, labels, gaps, overlap, sciVisible, ratio)를 포함한다.
- **금지어 확장**: `문제없음/OK/통과/good`에 더해 **`양호`/`클리핑 없음`/`비례 OK`/`깨끗함`/`정상`/`이상 없음`** 같은 긍정 단정은 그 캡처의 `overall == PASS`일 때만 쓴다. WARN/FAIL이면 정확한 게이트명 + 보이는 증상을 쓴다.
- **게이트 독립성**: 한 게이트 PASS가 다른 게이트 PASS를 뜻하지 않는다. **`miniHistory` PASS ≠ LCD 클리핑 없음.** "클리핑 없음"은 `lcd == PASS`일 때만 쓴다.
- **LCD 내부 비율 증상 번역**: `miniHistoryHeightOverLcdHeight` 또는 `lcdResultTopOverLcdHeight`가 WARN/FAIL이면 숫자만 반복하지 말고 원본 PNG에서 보이는 증상을 함께 말한다. 특히 current 값이 baseline보다 낮으면 `LCD content`가 위쪽으로 눌린 것이다: mini history row가 낮고, `LcdDivider` 가로바가 위로 올라가며, 결과 숫자 위치도 기준에서 벗어날 수 있다. 단, analyzer가 같은 숫자 픽셀 높이를 비교한 것이 아니면 "폰트가 작다/크다"로 쓰지 말고 "LCD 가로바/미니 히스토리/결과 숫자 위치가 기준과 어긋나는지 확인"으로 표현한다.
- **다건 요약**: N개 캡처를 요약할 때 PASS 아닌 캡처는 각각 `overall` + **모든 non-PASS 게이트명**을 명시한다. "주요 FAIL" 같은 칸에서 비율 외 게이트(특히 `lcd`)를 생략하지 않는다.
- **세로/가로 모두 확인**: 한 방향만 보고 캡처 전체를 OK라 하지 않는다(가로 `lcd` FAIL을 세로만 보고 놓치지 않는다).

## Workflow

1. Run or read `Analyze-AndroidDeviceMatrix.ps1` output for the evidence date. **`-BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json`을 같이 넘긴다** — 그러면 비율 편차 게이트가 합산되고 baseline 폴더의 고정 `calconly/` 기준 PNG와 evidence root의 `*-current-baseline-scale.png` 비교 이미지가 자동 생성된다.
2. Open the screenshot only after reading the numeric verdict.
3. For any final approval, inspect original-resolution PNGs, not resized thumbnails. At minimum inspect high-risk buckets: `lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, and `tab_s9_tablet` in every captured supported mode/orientation. If the user names a specific PNG, open that exact PNG before answering.
4. Check button label fit explicitly: `SCI/DEG/HIST/MEMO/SET`(또는 한국어 `기록`/`메모`/`설정`), memory keys, function keys, numeric keys, operators, and `=`. Text clipped by the button body is `FAIL`.
5. **baseline-scale 비교 (필수)**: 전체 사이즈 검증 마지막 단계에서는 baseline 폴더의 `calconly/baseline-<mode>-<orientation>-calconly.png`와 evidence root의 `device-<slug>-<mode>-<orientation>-<HHmmss>-current-baseline-scale.png`를 같은 크기로 띄워 시각 비교한다. 어긋난 항목(LCD 창 크기, 키 색·radius·gap)을 슬러그별로 보고한다. 같은 디자인의 비례 스케일이면 두 PNG는 거의 같아야 한다 (system bar, 폰트 미세 차이 제외). LCD 내부에서는 LCD 가로바와 결과 숫자 상단/하단/중심을 1px 단위로 비교한다. baseline 쪽으로 1px 이동하면 오차가 줄어드는 상태를 `PASS`로 보고하지 않는다. 새 evidence에서는 `upscale-pairs/`, `*-current-calconly.png`, `*-current-upscaled.png`를 만들지 않는다.
6. Before final approval/reporting, remove stale intermediate PNGs from the evidence date folder. Keep only current PNGs referenced by the latest `android-device-matrix-runlog.json` and their matching `*-current-baseline-scale.png`; do not keep older same-date PNGs beside the final set unless the user explicitly asks to preserve them.
7. Explain user-visible impact: LCD text clipping, button text clipping, cramped buttons, overlap, missing SCI keys, or excessive scaling drift.
8. Recommend fixes in priority order.
