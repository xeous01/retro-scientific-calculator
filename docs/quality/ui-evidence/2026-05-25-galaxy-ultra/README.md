# Galaxy S22 Ultra 실기기 전체 디자인 캡처 (단계 1.7)

S22 Ultra 실기기에서 모든 페이지를 portrait + landscape 두 방향으로 캡처한 결과물. 단계 1.5(레이아웃 baseline 고정) 이후, 단계 2~6의 ViewModel 바인딩 작업을 시작하기 전 "현재 코드 + 실기기" 기준점을 기록한다.

## 캡처 환경

| 항목 | 값 |
|---|---|
| Device model | SM-S908N (Galaxy S22 Ultra) |
| Android version | 16 |
| One UI version | 8.0 (`ro.build.version.oneui=80000`) |
| Serial | R5CT21P7QQA |
| Display | 1080 × 2316 / 411dp × 882dp / 420dpi (portrait), 882dp × 411dp (landscape) |
| APK | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| APK SHA-256 | `8DDC64526E68FEE2FEB40F9B630674F6930ED0840F2BAC4116875E49DF9FC16D` |
| Configuration | Debug ARM64 (`EmbedAssembliesIntoApk=true`) |
| 캡처 일시 | 2026-05-25 11:50–11:58 (KST) |
| 캡처 도구 | `scripts/agent-loop/Deploy-AndCapture.ps1 -Action capture -Target galaxy` |

회전 설정은 캡처 시작 전 `accelerometer_rotation=1, user_rotation=0`을 기록하고, 캡처 종료 후 동일하게 복구했다.

## 페이지 인벤토리

| 페이지 | Portrait | Landscape | 비고 |
|---|---|---|---|
| 메인 계산기 (기본) | [main-basic-portrait.png](main-basic-portrait.png) | [main-basic-landscape.png](main-basic-landscape.png) | LCD 미니히스토리 3줄, DEG, MR/M+/M-/MC, AC/⌫/% 등 |
| 메인 계산기 (SCI 토글) | [main-sci-portrait.png](main-sci-portrait.png) | [main-sci-landscape.png](main-sci-landscape.png) | sin/cos/tan/log/ln, 2ND, x²/1/x/!/ANS 등 확장 패널 |
| 히스토리 시트 | [history-portrait.png](history-portrait.png) | [history-landscape.png](history-landscape.png) | "계산 기록", CSV 내보내기 + 삭제 + 검색 |
| Settings | [settings-portrait.png](settings-portrait.png) | [settings-landscape.png](settings-landscape.png) | 햅틱/소리 슬라이더, 테마(클래식 그린), Pro 출시 도구 진입점 |
| 단위 변환 | [units-portrait.png](units-portrait.png) | [units-landscape.png](units-landscape.png) | 분류=길이, 즐겨찾기 / 최근 변환 패널 |
| 환율 변환 | [currency-portrait.png](currency-portrait.png) | [currency-landscape.png](currency-landscape.png) | USD → KRW, "환율 미조회 / 참고용 환율입니다." |
| 통계 | [statistics-portrait.png](statistics-portrait.png) | [statistics-landscape.png](statistics-landscape.png) | 1,2,3,4,5 입력 — 핵심/상세 결과 표시 |
| 그래프 | [graph-portrait.png](graph-portrait.png) | [graph-landscape.png](graph-landscape.png) | sin(x) 활성, TRIG RAD, XY/X/Y, 트레이스 |
| 진수 변환 (Programmer) | [programmer-portrait.png](programmer-portrait.png) | [programmer-landscape.png](programmer-landscape.png) | HEX→BIN, 즐겨찾기 / 최근 변환 |

총 18장. 캡처 직전 UI hierarchy XML도 `_ui_*.xml`로 병렬 보관(좌표 추적용).

## 캡처 절차 (재현용)

1. `accelerometer_rotation`, `user_rotation` 백업.
2. `Deploy-AndCapture.ps1 -Action install -Target galaxy -Configuration Debug -SkipBuild`로 Debug ARM64 APK 설치(이미 설치되어 있으면 생략).
3. `adb shell monkey -p com.seongji.retroscicalc -c android.intent.category.LAUNCHER 1`로 앱 실행, focus 확인.
4. portrait 잠금: `settings put system accelerometer_rotation 0; settings put system user_rotation 0`.
5. 페이지별 캡처:
   - 메인 기본 → SCI 토글 → 메인 SCI → SCI 토글 해제 → HIST → 히스토리 → BACK → SET → Settings → 도구 버튼 5종 순회(각각 캡처 후 BACK) → BACK으로 메인 복귀.
6. landscape 회전: `settings put system user_rotation 1`, 5번 반복.
7. 회전 복구: `settings put system user_rotation 0; settings put system accelerometer_rotation 1`.

도구 버튼 좌표는 portrait/landscape 각각 `_ui_settings_*.xml`의 `Settings_*Button` 노드 bounds를 참조한다.

## 정책 메모

- 본 캡처는 S22 Ultra **현재 코드 기준점** 기록이며, `fef64ce` 커밋의 보호된 baseline 증거를 덮어쓰지 않는다.
- 매트릭스(9 AVD) 비교 증거가 아니므로 안정화 게이트(SurfaceFlinger 3연속 확인)는 적용하지 않았다. 시각 QA용 단일 캡처.
- 테마는 기본값 "클래식 그린"만 캡처했다. 다른 테마(Pure Dark / Solar Light / Sepia) 회귀가 필요하면 별도 캡처 회차로 분리한다.
- 회전 변경 외의 시스템 설정(density, 내비게이션 모드, 개발자 옵션)은 변경하지 않았다.
