# SSIM 비교 시도 — 폐기 경위 (2026-05-29)

> 이 문서는 SSIM 기반 baseline 비교를 시도했다가 **본질적으로 부적합**하다는 사실을 확인하고 폐기한 경위를 남긴다. 다음 세션이 같은 시도를 반복하지 않도록 보관.

## 시도 요약

- 도구: `compare_ssim.py` (PIL + scikit-image) + `Compare-PngScaled.ps1` (PowerShell wrapper) — 모두 삭제됨
- 비교: baseline S22 Ultra 실기기 캡처(1080×2316) ↔ 다른 AVD current
- 전처리 모드 4종 비교: raw / crop 12-6 / crop+gray+blur / crop+edge(sobel)
- 임계값: 0.98 (초기 사용자 의도)

## 단순 raw 비교 결과 (32건)

| Slug | Mode | Orient | Size | SSIM | Verdict |
|------|------|--------|------|------|---------|
| galaxy-s22-ultra-user | basic | portrait | 1080x2316 | 0.7626 | FAIL |
| galaxy-s22-ultra-user | basic | landscape | 2316x1080 | 0.6834 | FAIL |
| galaxy-s22-ultra-user | sci | portrait | 1080x2316 | 0.7390 | FAIL |
| galaxy-s22-ultra-user | sci | landscape | 2316x1080 | 0.6577 | FAIL |
| lowend-compact | basic | portrait | 720x1600 | 0.5400 | FAIL |
| pixel-7a-compact | basic | portrait | 1080x2400 | 0.6541 | FAIL |
| pixel-8-standard | basic | portrait | 1080x2400 | 0.7178 | FAIL |
| samsung-s24-ultra-dense | basic | portrait | 1440x3120 | 0.6380 | FAIL |
| tab-s9-tablet | basic | portrait | 1600x2560 | 0.6350 | FAIL |
| xperia-1v-long-21x9 | basic | portrait | 1080x2520 | 0.7594 | FAIL |
| zfold7-inner-split | basic | portrait | 1968x2184 | 0.6586 | FAIL |
| zfold7-outer-narrow | basic | portrait | 968x2376 | 0.6527 | FAIL |

(나머지 슬롯은 0.49~0.76 범위, 모두 FAIL)

## 전처리 강화 시도 (basic portrait 8개)

| Slug | raw | crop | crop+gray | crop+edge |
|---|---|---|---|---|
| lowend-compact | 0.5400 | 0.5737 | 0.6269 | 0.5210 |
| pixel-7a-compact | 0.6541 | 0.6816 | 0.7052 | 0.6283 |
| pixel-8-standard | 0.7178 | 0.7740 | 0.7933 | 0.7356 |
| samsung-s24-ultra-dense | 0.6380 | 0.6838 | 0.7094 | 0.6237 |
| tab-s9-tablet | 0.6350 | 0.6441 | 0.6645 | 0.6037 |
| xperia-1v-long-21x9 | 0.7594 | 0.8283 | 0.8561 | 0.7787 |
| zfold7-inner-split | 0.6586 | 0.6568 | 0.6799 | 0.6144 |
| zfold7-outer-narrow | 0.6527 | 0.7006 | 0.7365 | 0.6409 |

표면 차이를 평탄화해도 0.62~0.86 사이에서 멈춤. 어떤 임계값도 의미 있는 판정 불가능.

## 결론

**SSIM은 우리 용도에 본질적으로 부적합**.

### 왜

- 우리 디자인 정책은 의도적으로 `scaleX ≠ scaleY` (non-uniform scale) — 같은 디자인이라도 기종마다 비율 자체가 다르게 배치됨
- SSIM은 7×7 윈도우로 픽셀별 휘도·대비·구조를 비교. 한 쪽을 리사이즈해도 디자인 요소들이 다른 좌표에 와서 "다른 사진"으로 잡힘
- baseline은 실기기(SM-S908N, One UI) ARM64 캡처이고 current는 AVD(AOSP Pixel-like) x64 캡처라 표면 차이도 큼

### 폐기 후 대안 (채택)

레이아웃 **비율 메트릭** 기반 비교로 전환:
- `scripts/agent-loop/Calculate-BaselineRatios.ps1` — baseline 4슬롯의 무차원 비율 추출 → `baseline-ratios.json`
- `scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1 -BaselineRatiosPath ...` — capture별 비율 편차 자동 게이트 합산
- `scripts/agent-loop/Compare-LayoutRatio.ps1` — 수동 검토용 독립 도구
- 결과: 같은 폴더의 `analyze-with-ratios.md` / `.json` 참고

비율 편차 임계값: PASS ≤ 3%, WARN ≤ 7%, FAIL > 7% (엄격).

## 다음 세션을 위한 교훈

같은 PNG를 가로/세로로 강제 리사이즈해 SSIM이 1.0에 가까워지는 것은 **합성된 케이스**(같은 픽셀을 늘인 거)에서만 통한다. 실제 매트릭스의 baseline vs current는 같은 디자인이라도 **다른 환경에서 새로 렌더링된 별개 캡처**라 픽셀 단위 비교가 통하지 않는다. "비율 검증"은 픽셀이 아니라 **메트릭 단위**로 해야 한다.
