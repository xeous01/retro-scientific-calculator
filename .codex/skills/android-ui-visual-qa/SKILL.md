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
- Other supported device sizes must be judged against S22 Ultra using non-uniform `scaleX` and `scaleY` for layout boxes: coordinates, area width/height, padding, and gaps scale.
- Strong A/C gap rule: LCD bounds mean the LCD outer panel/frame, not the inner glass/result text bounds. Button bounds mean the visible button body, excluding shadow. In every supported orientation/mode, the gap from the LCD outer panel bottom to the first button-row body top must match the representative button row gap `C` for that capture, and row/column gaps must match the S22 baseline scaled by `scaleY`/`scaleX`. The bottom `A` gap is measured from the last button body bottom to the inner frame bottom and compared with the top frame-to-LCD-outer `A`. These gap checks are numeric gates; do not downgrade them by visual impression alone.
- Box areas may stretch. Calculator rounded outer border thickness, LCD border thickness, button border thickness, divider strokes, calculator/LCD/button corner radius, and shadow offset/radius must scale from the S22 baseline with `scaleUniform = min(scaleX, scaleY)`, not with independent X/Y values. The calculator rounded outer border, LCD border, and button border must each keep equal horizontal and vertical stroke thickness within the same model. The calculator/LCD/button round shape and corner radius must remain isotropic, not elliptical. Text glyph dimensions must not stretch with `scaleX` or `scaleY`; glyph shape remains unwarped.
- Font size must scale with the scaled LCD/button/control size. By default, LCD result/expression fonts follow the LCD height ratio, and button/toolbar/scientific key fonts follow their button row height ratio. Text containers, horizontal padding, and available width follow `scaleX`. Glyph shape remains unwarped; never call horizontally stretched text OK. If width becomes the limiting factor, font clamp may reduce size, but fixed baseline font sizes across devices are not OK.
- Font scaling must still fit inside the visible control body. A font-size rule that makes Fold/Tablet button text clip vertically is wrong; clamp by both height and width before approval. Large-screen captures are not allowed to pass with oversized toolbar/memory/numeric labels.
- In landscape, every non-`=` button within the same capture must have the same vertical height. This includes `SCI/DEG/HIST/MEMO/SET`, memory keys, function keys, numeric keys, and operators. Model-to-model height differences are allowed.
- Only use text inverse `ScaleX = 1 / parentScaleX` as a temporary second-stage correction when a parent render transform cannot yet be removed; do not recommend global text `ScaleX > 1`.
- Do not recommend uniform scaling, letterboxing, or S22 Ultra baseline edits when the user is working on Android all-size support.
- Z Flip cover is unsupported and should be reported as `unsupported_by_policy`, not failed. Z Fold outer/inner support portrait only; Z Fold landscape is unsupported. Fold/Tablet must never show calculator+history split.

## Review Language

If any numeric gate is `FAIL`, the overall capture is `FAIL`.
If any numeric gate is `WARN` and none are `FAIL`, the capture is at best `WARN`.
Do not write "문제없음", "OK", "통과", or "good" for a capture with `WARN`/`FAIL`. State the exact gate and the visible symptom.

## Workflow

1. Run or read `Analyze-AndroidDeviceMatrix.ps1` output for the evidence date. **`-BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json`을 같이 넘긴다** — 그러면 비율 편차 게이트가 합산되고 `upscale-pairs/` 폴더도 자동 생성된다.
2. Open the screenshot only after reading the numeric verdict.
3. For any final approval, inspect original-resolution PNGs, not resized thumbnails. At minimum inspect high-risk buckets: `lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, and `tab_s9_tablet` in every captured supported mode/orientation. If the user names a specific PNG, open that exact PNG before answering.
4. Check button label fit explicitly: `SCI/DEG/HIST/MEMO/SET`(또는 한국어 `기록`/`메모`/`설정`), memory keys, function keys, numeric keys, operators, and `=`. Text clipped by the button body is `FAIL`.
5. **`upscale-pairs/` 비교 (필수)**: 전체 사이즈 검증 마지막 단계에서는 각 슬러그·슬롯마다 `baseline-<mode>-<orientation>-calconly.png`와 `<slug>-<mode>-<orientation>-current-upscaled.png`를 같은 크기로 띄워 시각 비교한다. 어긋난 항목(LCD 창 크기, 키 색·radius·gap)을 슬러그별로 보고한다. 같은 디자인의 비례 스케일이면 두 PNG는 거의 같아야 한다 (system bar, 폰트 미세 차이 제외).
6. Before final approval/reporting, remove stale intermediate PNGs from the evidence date folder. Keep only PNGs referenced by the latest `android-device-matrix-runlog.json` and the `upscale-pairs/` polder; do not keep older same-date PNGs beside the final set unless the user explicitly asks to preserve them.
7. Explain user-visible impact: LCD text clipping, button text clipping, cramped buttons, overlap, missing SCI keys, or excessive scaling drift.
8. Recommend fixes in priority order.
