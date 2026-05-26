# Galaxy S22 Ultra 실기기 baseline 갱신 보고

## 요약

- 요청: 현재 최종 프로그램을 사용자 갤럭시 실기기에서 확인한 뒤, 기존 S22 Ultra baseline 파일 전체 갱신.
- 대상 기기: `R5CT21P7QQA` / SM-S908N Galaxy S22 Ultra.
- APK: `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk`
- APK SHA-256: `E00C909668CE5313C4F71384F87677BE56533A678FB9947463C8C96A97079869`
- 갱신 대상: `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`
- 백업 위치: `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-before-refresh-174641/`

## 갱신 결과

- PNG baseline 18장 갱신 완료.
- UI hierarchy XML 7개 갱신 완료.
- `README.md`의 baseline 갱신 정책과 캡처 메타데이터 갱신 완료.
- 실기기 회전 설정은 캡처 후 원래 값으로 복구했다.

## 백업본 대비 픽셀 비교

| 파일 | diffPercent | diffPixels |
|---|---:|---:|
| `currency-landscape.png` | 0.47 | 11,839 |
| `currency-portrait.png` | 0.42 | 10,412 |
| `graph-landscape.png` | 0.47 | 11,839 |
| `graph-portrait.png` | 0.42 | 10,407 |
| `history-landscape.png` | 0.98 | 24,613 |
| `history-portrait.png` | 1.74 | 43,424 |
| `main-basic-landscape.png` | 23.16 | 579,289 |
| `main-basic-portrait.png` | 35.33 | 883,801 |
| `main-sci-landscape.png` | 32.59 | 815,235 |
| `main-sci-portrait.png` | 37.41 | 935,664 |
| `programmer-landscape.png` | 0.47 | 11,839 |
| `programmer-portrait.png` | 0.42 | 10,412 |
| `settings-landscape.png` | 0.46 | 11,629 |
| `settings-portrait.png` | 0.42 | 10,459 |
| `statistics-landscape.png` | 0.47 | 11,839 |
| `statistics-portrait.png` | 0.42 | 10,407 |
| `units-landscape.png` | 0.47 | 11,840 |
| `units-portrait.png` | 0.42 | 10,440 |

총 18장 모두 변경됐다. 최대 diff는 `main-sci-portrait.png`의 `37.407407%`, 최소 diff는 `graph-portrait.png`의 `0.416067%`다.

## 확인 메모

- 메인 계산기 4장은 이번 portrait toolbar/레이아웃 변경이 반영되어 diff가 크게 나왔다.
- 도구 페이지들은 대부분 상태바 시간, 미세 렌더링, 현재 저장 데이터 차이 중심으로 0.4~1%대 diff다.
- 대표 샘플로 `main-basic-portrait.png`, `main-sci-landscape.png`, `settings-portrait.png`, `units-landscape.png`를 시각 확인했다.
