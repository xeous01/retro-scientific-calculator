# Android 디바이스 매트릭스 리포트 — 2026-05-30

**생성:** 2026-05-30T17:21:57.5621456+09:00
**런로그:** [android-device-matrix-runlog.json](android-device-matrix-runlog.json)
**숫자 분석:** [android-device-matrix-analysis.md](android-device-matrix-analysis.md)
**APK:** `E:\workspace\TEST\src\ScientificCalculator.Mobile\bin\Debug\net9.0-android\android-x64\com.seongji.retroscicalc-Signed.apk`
**전체 실행:** 72분

## 모델별 판정

| 슬러그 | 상태 | 세로 Basic | 세로 SCI+ | 가로 Basic | 가로 SCI+ | 부팅 초 | 캡처 초 | dump 호출 |
|---|---|---|---|---|---|---|---|---|
| lowend_compact | ok | OK | OK | OK | OK | 54.2 | 126.6 | 7 |
| pixel_7a_compact | ok | OK | OK | OK | OK | 59.6 | 134.8 | 7 |
| pixel_8_standard | ok | OK | OK | OK | OK | 64.6 | 132.9 | 7 |
| galaxy_s22_ultra_user | ok | OK | OK | OK | OK | 54.3 | 127.6 | 7 |
| samsung_s24_ultra_dense | ok | OK | OK | OK | OK | 65.4 | 148.8 | 7 |
| xperia_1v_long_21x9 | ok | OK | OK | OK | OK | 26.9 | 180.5 | 7 |
| zflip6_cover_square | unsupported_by_policy | N/A policy | N/A policy | N/A policy | N/A policy |  |  |  |
| zfold7_outer_narrow | ok | OK | OK | N/A policy | N/A policy | 54.5 | 92.7 | 4 |
| zfold7_inner_split | ok | OK | OK | N/A policy | N/A policy | 55.6 | 93.1 | 4 |
| tab_s9_tablet | ok | OK | OK | OK | OK | 59.9 | 127.5 | 7 |
| classic_16x9 | ok | OK | OK | OK | OK | 55.4 | 125.1 | 7 |
| midrange_18x9 | ok | OK | OK | OK | OK | 59.9 | 149.7 | 7 |
| budget_hdpi | ok | OK | OK | OK | OK | 60.5 | 125.2 | 7 |
| legacy_mdpi | ok | OK | OK | OK | OK | 60 | 124.8 | 7 |
| flagship_xxxhdpi | ok | OK | OK | OK | OK | 59.5 | 130.8 | 7 |

## 요약

- OK 캡처: 52
- WARN 캡처(빈 파일/작은 파일): 0
- 누락 캡처: 0
- 정책상 미지원 캡처: 8
- 실패 모델 행: 0
- uiautomator dump 7회 초과 모델(SSOT 10.1 목표): 0

## 참고

- 이 리포트는 `Capture-AndroidDeviceMatrix.ps1`가 자동 생성한다(SSOT 9.8).
- `android-device-matrix-analysis.md`의 숫자 게이트는 심각도 하한이다. FAIL/WARN은 이후 시각 검토에서 OK로 낮춰 말하면 안 된다.
- 시각 검증은 숫자 게이트를 대체하지 않고, 그 위에 설명과 우선순위를 덧붙인다.
- 모델별 참고 사항은 `android-device-matrix-runlog.json`의 `notes[]` 필드를 본다.
