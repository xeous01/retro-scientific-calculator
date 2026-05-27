# Galaxy S22 Ultra 실기기 보호 baseline (2026-05-25)

> **이 폴더는 보호 baseline이다. 일반 수정/검증 루프에서는 수정/삭제/덮어쓰기 하지 않는다.**
> 단계 2~6 이후의 모든 UI 회귀 점검은 이 폴더의 PNG/XML과 비교한다.
> baseline을 갱신해야 한다면 사용자가 명시적으로 "S22 실기기 baseline refresh" 또는 동등한 요청을 한 경우에만, **이 기존 폴더의 파일을 덮어쓰는 방식**으로 갱신한다. 폴더명의 `2026-05-25`는 식별자이며 새 날짜 폴더를 만들지 않는다.

S22 Ultra 실기기에서 모든 페이지를 portrait + landscape 두 방향으로 캡처한 결과물. 단계 1.5(레이아웃 baseline 고정) 직후, 단계 2~6의 ViewModel 바인딩 작업을 시작하기 전 "현재 코드 + 실기기"를 잠근 사진이다.

## 캡처 환경

| 항목 | 값 |
|---|---|
| Device model | SM-S908N (Galaxy S22 Ultra) |
| Android version | 16 |
| One UI version | 8.0 (`ro.build.version.oneui=80000`) |
| Serial | R5CT21P7QQA |
| Display | 1080 × 2316 / 411dp × 882dp / 420dpi (portrait), 882dp × 411dp (landscape) |
| Source commit | `ff86d14` + working tree changes (LCD/버튼 수직 gap 재정렬, portrait/landscape 버튼 높이 정리, 가로→세로 복귀 row 찌그러짐 guard 적용 후) |
| APK | `src/ScientificCalculator.Mobile/bin/Debug/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| APK SHA-256 | `88840C576909AAB62A581C9B6B26427CE4892ED42E31958495C59E2ABDD6A92D` |
| Configuration | Debug ARM64 (`EmbedAssembliesIntoApk=true`) |
| 캡처 일시 | 2026-05-27 19:18–19:19 (KST) |
| 캡처 도구 | `.agent-loop/Refresh-GalaxyS22Baseline.ps1` (`adb screencap`/`uiautomator dump`, 기존 baseline 백업 후 덮어쓰기) |

회전 설정은 캡처 시작 전 `accelerometer_rotation=1, user_rotation=0`을 기록하고, 캡처 종료 후 동일하게 복구했다.

## 페이지 인벤토리 (18장)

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

캡처 직전 UI hierarchy XML도 `_ui_*.xml`로 병렬 보관(좌표 추적용).

## 다른 baseline과의 관계

| 항목 | 위치 | 출처 | 역할 |
|---|---|---|---|
| **에뮬레이터 매트릭스 baseline** | `docs/quality/ui-evidence/2026-05-24/` | 커밋 `fef64ce` 시점, 9개 AVD | 다른 화면 크기(Pixel 7a/8/S24U/Fold/Tablet/Xperia/lowend)의 비균등 scale 정책 기준 |
| **실기기 전체 페이지 baseline** *(본 폴더)* | `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/` | 커밋 `f3548ec` 시점, SM-S908N 실기기 | 모든 페이지(메인/히스토리/Settings/Units/Currency/Stats/Graph/Programmer) × 양방향의 시각 회귀 비교 기준 |

두 baseline은 서로를 대체하지 않는다. 매트릭스 baseline은 *다른 디바이스가 S22 Ultra를 어떻게 따라잡는지* 기준이고, 본 폴더는 *S22 Ultra 자신이 단계 2~6에서 깨지지 않는지* 기준이다.

## 회귀 점검 시 사용법

1. 단계 2~6 작업 후 같은 디바이스(SM-S908N)에 같은 Configuration(Debug ARM64)으로 다시 캡처한다.
2. 일반 회귀 점검이면 새 캡처를 `docs/quality/ui-evidence/<오늘 날짜>/` 아래에 저장하고 본 폴더와 비교한다.
3. 사용자가 baseline 갱신을 명시 승인한 경우에만 본 폴더의 기존 파일을 덮어쓴다. 덮어쓰기 전 기존 PNG/XML은 evidence 백업 폴더에 보관한다.
4. 페이지별로 본 폴더의 PNG와 1:1로 시각 비교한다. 다음 항목 우선 확인:
   - 계산기 라운드 외곽 테두리 굵기 (가로=세로)
   - LCD 창 라운드/테두리, 텍스트 glyph 크기
   - 버튼 라운드(타원 변형 여부), landscape에서 `=` 외 버튼 높이 동일성
   - LCD 미니히스토리 3줄 유지
   - 각 페이지의 한국어 라벨/즐겨찾기 패널 위치
4. 차이를 발견하면 "단계 N에서 무엇이 바뀌어 baseline 대비 무엇이 깨졌는지" 로 보고한다.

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

- 본 폴더는 `.gitignore`의 `!docs/quality/ui-baseline/**/*.png` 화이트리스트로 PNG까지 git에 잠겨있다. PNG 18장이 영구 git history에 포함된다.
- 2026-05-26 갱신 직전 파일 백업: `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-before-refresh-174641/`.
- 2026-05-27 17:00 갱신 직전 파일 백업: `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-170006/`.
- 2026-05-27 19:18 갱신 직전 파일 백업: `docs/quality/ui-evidence/2026-05-27/galaxy-s22-baseline-before-refresh-191829/`.
- 매트릭스(9 AVD) 비교 증거가 아니므로 안정화 게이트(SurfaceFlinger 3연속 확인)는 적용하지 않았다. 시각 QA용 단일 캡처.
- 테마는 기본값 "클래식 그린"만 캡처했다. 다른 테마(Pure Dark / Solar Light / Sepia) 회귀가 필요하면 별도 캡처 회차로 분리한다.
- 회전 변경 외의 시스템 설정(density, 내비게이션 모드, 개발자 옵션)은 변경하지 않았다.
