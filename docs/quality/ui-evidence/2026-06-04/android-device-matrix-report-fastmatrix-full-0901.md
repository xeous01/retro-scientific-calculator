# Android 디바이스 매트릭스 리포트 — 2026-06-04

**생성:** 2026-06-04T09:53:49.1452935+09:00
**런로그:** [android-device-matrix-runlog.json](android-device-matrix-runlog.json)
**숫자 분석:** [android-device-matrix-analysis.md](android-device-matrix-analysis.md)
**APK:** `E:\workspace\TEST\src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.seongji.retroscicalc-Signed.apk`
**LCD seed:** `1,234,567,890`
**전체 실행:** 55.1분

## 모델별 판정

| 슬러그 | 상태 | 세로 Basic | 세로 SCI+ | 가로 Basic | 가로 SCI+ | 부팅 초 | 캡처 초 | dump 호출 |
|---|---|---|---|---|---|---|---|---|
| lowend_compact | ok | OK | OK | OK | OK | 45.3 | 135.2 | 13 HIGH |
| pixel_7a_compact | ok | OK | OK | OK | OK | 50.4 | 137 | 13 HIGH |
| pixel_8_standard | ok | OK | OK | OK | OK | 54.6 | 141 | 13 HIGH |
| galaxy_s22_ultra_user | failed | FAIL | FAIL | FAIL | FAIL | 50.2 |  |  |
| samsung_s24_ultra_dense | ok | OK | OK | OK | OK | 50.3 | 137.3 | 13 HIGH |
| xperia_1v_long_21x9 | ok | OK | OK | OK | OK | 55.4 | 140.7 | 13 HIGH |
| zflip6_cover_square | unsupported_by_policy | N/A policy | N/A policy | N/A policy | N/A policy |  |  |  |
| zfold7_outer_narrow | ok | OK | OK | N/A policy | N/A policy | 50.2 | 118.6 | 8 HIGH |
| zfold7_inner_split | ok | OK | OK | N/A policy | N/A policy | 55.7 | 106.9 | 8 HIGH |
| tab_s9_tablet | ok | OK | OK | OK | OK | 50.3 | 137.1 | 13 HIGH |
| classic_16x9 | ok | OK | OK | OK | OK | 50.3 | 135.6 | 13 HIGH |
| midrange_18x9 | ok | OK | OK | OK | OK | 50.2 | 136.1 | 13 HIGH |
| budget_hdpi | ok | OK | OK | OK | OK | 45.1 | 135.4 | 13 HIGH |
| legacy_mdpi | ok | OK | OK | OK | OK | 45.1 | 134.2 | 13 HIGH |
| flagship_xxxhdpi | ok | OK | OK | OK | OK | 45 | 137.1 | 13 HIGH |

## 요약

- OK 캡처: 48
- WARN 캡처(빈 파일/작은 파일): 0
- 누락 캡처: 4
- 정책상 미지원 캡처: 8
- 실패 모델 행: 1
- uiautomator dump 7회 초과 모델(SSOT 10.1 목표): 13
- 10분 초과 모델: 0
- 20분 초과 모델: 0
- 30분 초과 모델(SLA 실패): 0

## 실패 모델 — 재시도 후보

```powershell
pwsh -NoProfile -File .\scripts\agent-loop\Capture-AndroidDeviceMatrix.ps1 -Slugs galaxy_s22_ultra_user
```

## 참고

- 이 리포트는 `Capture-AndroidDeviceMatrix.ps1`가 자동 생성한다(SSOT 9.8).
- 기본 매트릭스 캡처는 LCD 결과에 `1,234,567,890`을 표시해 콤마와 긴 결과 텍스트 여백을 검증한다. 필요할 때만 `-SeedDisplayValue ''`로 비활성화한다.
- 한 모델이 30분 이상 걸리면 정상 완료로만 보고하지 않고 `timings`와 `notes[]`로 병목을 확인한다. 전체 매트릭스 목표 시간은 30~50분대다.
- `android-device-matrix-analysis.md`의 숫자 게이트는 심각도 하한이다. FAIL/WARN은 이후 시각 검토에서 OK로 낮춰 말하면 안 된다.
- 시각 검증은 숫자 게이트를 대체하지 않고, 그 위에 설명과 우선순위를 덧붙인다.
- 모델별 참고 사항은 `android-device-matrix-runlog.json`의 `notes[]` 필드를 본다.
