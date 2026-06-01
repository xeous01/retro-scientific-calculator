---
name: baseline-ratio-compare
description: Use when verifying whether a non-S22 Android capture has the same proportional design as the S22 Ultra baseline. Triggers include "비율 동일?", "다른 기종 디자인 같아?", "기종 간 비례 동일성", "baseline 비율 비교", "다른 해상도 같은 디자인?", or after running the device matrix when a S22 Ultra baseline-vs-current proportional check is needed. Do NOT use for pixel-identical no-op verification (Compare-PngPair.ps1) or for picking up subtle pixel regressions on the same device (visual-qa).
---

# Baseline 비율 비교 (Layout Ratio Compare)

## 무엇을 하는 스킬

S22 Ultra baseline과 다른 기종 current가 **같은 디자인의 비례 스케일인가**를 판정한다.

비교 단위는 픽셀이 아니라 **무차원 비율 메트릭** — LCD 폭이 프레임의 몇 %인가, 키 높이가 프레임의 몇 %인가, 키 간 가로 gap이 키 폭의 몇 배인가 등. 같은 디자인이면 해상도가 달라도 이 비율은 같아야 한다.

## 왜 이 스킬이 필요한가

`Compare-PngPair.ps1`은 해상도가 다르면 즉시 `dim mismatch`로 종료한다. 우리 baseline(S22 Ultra 실기기, 1080×2316)과 lowend(720×1600), Tab S9(1600×2560) 등은 모두 해상도가 다르므로 픽셀 단위 비교 자체가 불가능하다.

또한 SSIM 같은 픽셀 구조 유사도도 이 용도에는 부적합하다 — 우리 정책이 의도적으로 `scaleX ≠ scaleY`라 같은 디자인이라도 SSIM이 0.5~0.8 수준에 머문다 (`docs/quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md` 참조).

해결: 픽셀 색상이 아니라 **레이아웃 비율** (LCD 크기, 키 크기, gap 간격 등)을 비교한다. 비율은 무차원이라 해상도/density 무관하게 같은 디자인이면 같은 값이 된다.

## 어떻게 호출하는가

### 전체 매트릭스에 자동 적용 (권장)

`Analyze-AndroidDeviceMatrix.ps1`에 `-BaselineRatiosPath`를 넘기면 capture별로 비율 편차를 측정해 verdict에 합산한다.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Analyze-AndroidDeviceMatrix.ps1 `
  -EvidenceDir docs\quality\ui-evidence\<날짜> `
  -BaselineRatiosPath docs\quality\ui-baseline\galaxy-s22-ultra-user-2026-05-25\baseline-ratios.json
```

결과 마크다운(`android-device-matrix-analysis.md`)에 `비율 편차` 컬럼이 추가되고, FAIL이면 전체 verdict에 합산된다.

### 단일 capture 또는 수동 검토

`Compare-LayoutRatio.ps1`을 직접 호출.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Compare-LayoutRatio.ps1 `
  -CurrentMetricsPath docs\quality\ui-evidence\<날짜>\android-device-matrix-analysis.json `
  -Slug lowend_compact `
  -Mode basic `
  -Orientation portrait
```

`-Slug`/`-Mode`/`-Orientation`은 선택 (생략 시 전체 매트릭스 처리).

### baseline 비율 갱신

baseline PNG/XML이 갱신되면 (`docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`를 덮어쓴 직후) 비율도 다시 추출해야 한다.

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Calculate-BaselineRatios.ps1
```

결과는 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/baseline-ratios.json`에 저장된다.

## 비율 메트릭 목록

| 메트릭 | 정의 | 기대값 (S22 baseline, basic portrait 예시) |
|---|---|---|
| `lcdWidthRatio` | LCD 외곽 폭 / 프레임 내부 폭 | 0.931 |
| `lcdHeightRatio` | LCD 외곽 높이 / 프레임 내부 높이 | 0.269 |
| `keyWidthRatio` | 키 최소 폭 / 프레임 내부 폭 | 0.225 |
| `keyHeightRatio` | 키 최소 높이 / 프레임 내부 높이 | 0.082 |
| `columnGapOverKeyWidth` | 열 간격 / 키 폭 | 0.044 |
| `rowGapOverKeyHeight` | 행 간격 / 키 높이 | 0.060 |
| `lcdToFirstOverRowGap` | 예전 LCD↔첫 행 gap / 대표 행 gap | 현재 정책에서는 제외: LCD↔첫 행은 A gap |
| `topAOverBottomA` | 상단 A gap / 하단 A gap | ~1.0 (정책상) |

## 임계값

**PASS ≤ 3%, WARN ≤ 7%, FAIL > 7%** (엄격).

각 메트릭의 편차 = `|baseline - current| / baseline × 100`. capture별 verdict는 모든 메트릭의 최악값을 따른다 (`Join-Verdict`).

임계값은 `baseline-ratios.json`의 `thresholds` 필드에 잠겨 있다. 변경하려면 SSOT `docs/agents/emulator-loop.md` 9장과 baseline-ratios.json을 같이 갱신한다.

## 도구 분담

| 용도 | 도구 |
|---|---|
| 같은 환경 PNG no-op 확인 (baseline 갱신 전, 빌드 캐시 비교) | `Compare-PngPair.ps1` |
| **다른 해상도 기종 간 비례 스케일 동일성** | **이 스킬 (`Compare-LayoutRatio.ps1` 또는 Analyze 통합)** |
| 캡처 OK?·LCD 잘림·버튼 과밀 같은 시각 QA | `android-ui-visual-qa` 스킬 |

## 자주 하는 실수

- baseline 4슬롯 외의 화면(통화 변환, 그래프 등)에는 baseline 비율이 없다. Analyze가 자동 스킵한다.
- 정책상 미지원(Z Flip cover, Z Fold landscape) capture는 ratio 비교에서 자동 제외된다.
- baseline-ratios.json은 baseline PNG/XML과 같은 폴더(`docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`)에 두는 게 SSOT다. baseline 갱신 시 `Calculate-BaselineRatios.ps1`을 같이 돌려 ratios도 갱신한다. 잊으면 갱신 전 비율로 매트릭스 게이트가 돈다.
- SSIM 같은 픽셀 구조 유사도로 같은 검증을 다시 시도하지 않는다. `docs/quality/ui-evidence/2026-05-29/ssim-baseline-rollout.md`에 폐기 이유가 정량적으로 기록됨.

## 보고 무결성

판정 표현은 `android-ui-visual-qa`의 **보고 무결성 (Reporting Integrity)** 룰을 따른다. 핵심: 캡처 판정은 analyzer의 캡처별 **전체 게이트 한 줄**(`Analyze-AndroidDeviceMatrix.ps1`의 per-capture 요약, non-PASS만 `-FailuresOnly`)을 인용하고, `ratioDeviations`만 뽑는 부분 추출로 판정을 만들지 않는다. 비율이 PASS라도 `lcd`/`gaps` 등 다른 게이트가 FAIL일 수 있으므로 `overall != PASS`인 캡처에 `양호/OK/클리핑 없음`을 쓰지 않는다.
