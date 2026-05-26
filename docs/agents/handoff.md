# 인수인계 노트 (Codex ↔ Claude 공통)

이 파일은 한 세션의 마지막 상태와 "다음에 뭐 할 수 있는지"를 다음 세션(Codex이든 Claude이든)이 그대로 이어받을 수 있게 적어 두는 한 곳이다. **사용자가 "다음에 뭐 해?", "계획 중 남은 게 뭐야?", "이어서 작업해", "인수인계", "직전 세션 요약" 같은 말을 하면 가장 먼저 이 파일을 읽는다.**

라우팅 등록은 [CLAUDE.md](../../CLAUDE.md) / [AGENTS.md](../../AGENTS.md) 라우팅 인덱스에 있다.

## 갱신 규칙

- **세션을 마치기 전에 이 파일을 갱신한다.** 사용자에게 "끝났다 / 다음 뭐 할까?" 식으로 보고하기 직전이 갱신 시점이다. 갱신하지 않은 채로 세션을 종료하면 다음 세션이 사용자에게 다시 물어야 한다.
- **다음 4개 섹션을 항상 함께 갱신한다**: ① 직전 세션 요약(1~3줄), ② 현재 상태(브랜치/최근 커밋/디바이스), ③ 백로그(다음에 할 수 있는 일), ④ 컨텍스트/유의 사항.
- **백로그 항목 형식**: 한 줄 제목 + 트리거(어떤 사용자 발화나 상황에서 이걸 꺼낼지) + 스코프(얼마나 큰 작업인지) + 폰/AVD 필요 여부.
- **완료한 항목은 즉시 백로그에서 제거**한다. 백로그는 "현재 시점의 살아있는 다음 옵션"만 담는다 — git log를 다시 만드는 게 아니다.
- **갱신 출처 표기**: 각 갱신 끝에 `(updated: YYYY-MM-DD, by Claude|Codex, commit <short-sha>)` 한 줄. 이 줄이 stale인지 판단하는 신호.
- Codex/Claude 양쪽이 같은 규칙을 따른다. 한쪽이 갱신을 빼먹으면 다른 쪽이 사용자에게 다시 물어야 하므로 비용이 양쪽에 똑같이 떨어진다.
- 백로그가 비면 "현재 백로그 없음"이라고 명시한다. 빈 섹션을 두지 않는다.

## 직전 세션 요약

2026-05-26 Codex baseline 갱신 세션: 사용자가 실기기 갤럭시에서 확인 후 기존 S22 baseline 전체 갱신을 요청해 `R5CT21P7QQA`에서 현재 Debug ARM64 APK 기준으로 baseline PNG 18장과 UI XML 7개를 `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`에 덮어썼다. 갱신 전 파일은 `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-before-refresh-174641/`에 백업했고, 비교 보고서는 `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-refresh-report.md`에 남겼다. PNG 18장 모두 변경됐고, 메인 4장은 23~37% diff, 도구 페이지는 대부분 0.4~1%대 diff다.

2026-05-26 Codex 수정 세션: 사용자가 `device-lowend-compact-basic-113554-current.png`의 `SCI` 버튼이 비율대로 줄지 않는다고 지적해 portrait toolbar(`SCI`/`DEG`/`HIST`/`MEMO`/`SET`) 높이와 폰트를 S22 기준 `ScaleY`에 태웠다. lowend 최신 캡처에서 `SCI`는 기존 48dp 고정 높이에서 약 37.5dp로 내려갔고, 폭은 기존처럼 5분할 툴바 폭을 유지한다. 중간에 `Grid.RowDefinitions` 문자열 바인딩 시도가 Android 런타임 레이아웃을 깨뜨려 폐기했고, named `RowDefinition` + code-behind `GridLength` 적용으로 확정했다. 테스트 34/34 PASS, Debug x64 publish 성공, `lowend_compact` + `galaxy_s22_ultra_user` subset 매트릭스 최신 행은 모두 PASS다.

2026-05-26 Codex 수정 세션: Fold/Tablet 룰 위반을 코드로 수정했다. `LargeScreen`/`LargeLandscape`에서 오른쪽 `LargeScreenSidePanel`을 끄고, `LargeScreenHost`/`CalculatorShell`을 `Fill`로 바꿔 큰 화면에서 계산기 본체가 가용 폭을 쓰도록 했다. landscape LCD 결과 오른쪽 패딩을 `8dp`로 복구했고, Fold inner처럼 system bar 때문에 앱 영역이 near-square인 큰 화면은 portrait 레이아웃으로 남기도록 `MainViewModel.SetViewportSize` ratio 정책을 추가했다. 최종 subset 재캡처 `zfold7_inner_split` + `tab_s9_tablet`는 최신 행 기준 모두 PASS/UNSUPPORTED 정책값이며 split 패널은 사라졌다.

2026-05-26 Codex QA 확인: 사용자가 [docs/quality/ui-evidence/2026-05-26/](../quality/ui-evidence/2026-05-26/) 캡처가 Fold/Tablet 룰에 맞는지 물어 숫자 분석과 PNG를 확인했다. `android-device-matrix-analysis.md` 전체 총평은 FAIL. Fold/Tablet 관점에서는 `zfold7_outer_narrow` portrait는 PASS이고 landscape 미지원 표기도 맞지만, `zfold7_inner_split` portrait는 LCD 패딩 2.1dp WARN이며 캡처에 오른쪽 `HIST/MEMO` 패널이 보여 split 금지 룰 위반이다. `tab_s9_tablet` portrait는 숫자상 PASS지만 landscape Basic/SCI는 LCD 패딩 1.2dp FAIL이고 오른쪽 `HIST/MEMO` 패널이 보여 Tablet split 금지 룰 위반이다.

2026-05-26 Claude 후속 세션: 메모리 행 흡수 리팩토링(`bef5541`)이 다른 폼팩터를 망가뜨리지 않았는지 확인하기 위해 8개 AVD(lowend/pixel_7a/pixel_8/s22_ultra 제외/s24_dense/xperia/zfold_outer/zfold_inner/tab_s9) 전수 매트릭스 캡처를 35.2분 동안 실행. 28/28 캡처 OK, WARN/누락/실패 모델 0. 2026-05-24 매트릭스(흡수 전)와 비교한 결과 **세로모드 LCD 패딩과 키 최소 크기가 광범위하게 개선됨**(예: pixel_7a basic portrait LCD 0dp→8dp, 키 81.7×32→73×50.7). 즉 메모리 흡수 회귀는 없고 오히려 개선됨. 가로모드 LCD 패딩 1.2~1.9dp FAIL은 5월 24일에도 동일했던 **pre-existing 문제**라 이번 작업과 무관. 단 `zfold7_inner_split` portrait LCD 패딩이 7.7dp(PASS) → 2.1dp(WARN)로 좁아진 한 건은 잠재 회귀 후보로 별도 조사 권장.

## 현재 상태

- 브랜치: `feat/observability-smoke` (push 안 됨, 로컬 only)
- 최근 커밋:
  - `89df348` docs(agents): 세션 간 인수인계 노트 + 백로그 SSOT 추가
  - `8d30b18` docs(agents): baseline 갱신 흐름 + 메모리 행 흡수 정책 SSOT 명문화
  - `bef5541` refactor(layout): 타기종 적용 준비 완료(메모리 버튼 별도 관리 안함)
- 워킹 트리: 수정 있음. Codex 변경: `src/ScientificCalculator.Mobile/MainPage.xaml`, `MainPage.xaml.cs`, `ViewModels/MainViewModel.cs`, `tests/.../MainPageXamlTests.cs`, `tests/.../MainViewModelTests.cs`, `tests/.../BaselineSnapshot.json`, `docs/agents/project-memory.md`, `docs/agents/handoff.md`. 기존 변경으로 보이는 `docs/agents/emulator-loop.md`도 남아 있음.
- 이번 추가 변경: `Services/S22UltraSizing.cs`에 portrait toolbar 기준값을 추가했고, `MainViewModel`에 `PortraitToolbarHeight`/`PortraitToolbarFontSize`/`PortraitToolbarSetFontSize` 계산 속성을 추가했다. `MainPage.xaml` toolbar 버튼은 이 속성에 바인딩하고, row 높이는 `MainPage.xaml.cs`에서 named `RowDefinition`에 `GridLength`로 적용한다.
- 디바이스 상태:
  - 갤럭시 S22 Ultra (`R5CT21P7QQA`): 현재 코드 Debug ARM64 embedded APK 설치/실행 후, 사용자 승인에 따라 이 폰 캡처로 locked S22 baseline 파일 갱신까지 완료.
  - AVD `DeviceMatrix_lowend_compact`: 사용자 수동 확인용으로 창모드 실행 중일 수 있음. 최신 Debug x64 APK를 `-SkipBuild`로 설치/실행했고, 앱 launch `Status: ok`, `TotalTime=7012ms`, `WaitTime=7024ms`.
  - AVD `DeviceMatrix_*` 나머지: 매트릭스 끝나면서 차례로 emu kill 됐다(스크립트가 알아서 종료). 다음 세션이 다시 깨우려면 `ANDROID_AVD_HOME=E:\workspace\TEST\.android-device-matrix`.
  - x64 Debug APK: 14:18경 Codex 수정 코드로 재빌드됨.
- 관련 테스트: `MainPageXamlTests` + `MainViewModelTests.PortraitToolbarSizingFollowsS22ScaleY`/`SetViewportSize*` + `XamlBaselineSnapshotTests` + `ScaleContextTests` 34/34 통과. Debug x64 APK publish 성공.
- 최신 toolbar subset 산출물:
  - `lowend_compact` latest: `device-lowend-compact-basic-170521-current.png`, `device-lowend-compact-sci-170538-current.png`, `device-lowend-compact-sci-170556-current.png`, `device-lowend-compact-basic-170613-current.png`
  - `galaxy_s22_ultra_user` latest: `device-galaxy-s22-ultra-user-basic-171038-current.png`, `device-galaxy-s22-ultra-user-sci-171057-current.png`, `device-galaxy-s22-ultra-user-sci-171117-current.png`, `device-galaxy-s22-ultra-user-basic-171136-current.png`
  - 최신 숫자 게이트: lowend basic/sci portrait/landscape PASS, S22 current basic/sci portrait/landscape PASS. `android-device-matrix-analysis.md` 전체 총평은 같은 날짜 폴더의 예전 실패 행까지 합산되어 FAIL로 보일 수 있으므로 latest timestamp 행을 기준으로 본다.
  - baseline pixel compare: S22 locked baseline `main-basic-portrait.png` vs 최신 S22 current `device-galaxy-s22-ultra-user-basic-171038-current.png`는 `diffPercent=87.057946`로 pixel identical이 아니다. 실기기 baseline/에뮬레이터 current, 언어/상태바/히스토리 차이가 섞여 layout-only 비교가 아니다.
- 실기기 baseline refresh:
  - 갱신 대상: `docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/`
  - 갱신 파일: PNG 18장, XML 7개, README 1개.
  - 백업: `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-before-refresh-174641/`
  - 보고서: `docs/quality/ui-evidence/2026-05-26/galaxy-s22-baseline-refresh-report.md`
  - APK SHA-256: `E00C909668CE5313C4F71384F87677BE56533A678FB9947463C8C96A97079869`
- 최종 매트릭스 subset 산출물: [docs/quality/ui-evidence/2026-05-26/](../quality/ui-evidence/2026-05-26/)
  - `device-zfold7-inner-split-basic-142135-current.png`
  - `device-zfold7-inner-split-sci-142150-current.png`
  - `device-tab-s9-tablet-basic-142453-current.png`
  - `device-tab-s9-tablet-sci-142508-current.png`
  - `device-tab-s9-tablet-sci-142525-current.png`
  - `device-tab-s9-tablet-basic-142540-current.png`
  - `android-device-matrix-report.md` 생성 2026-05-26T14:25:53, subset 7.2분, 실패 모델 0.
  - 최신 숫자 게이트: `zfold7_inner_split` basic/sci portrait PASS, landscape UNSUPPORTED; `tab_s9_tablet` basic/sci portrait/landscape PASS. `android-device-matrix-analysis.md`의 `overall=FAIL`은 같은 날짜 폴더에 남아 있는 이전 일반폰 landscape 실패 행까지 합산된 결과다.

## 백로그 (다음에 할 수 있는 일)

각 항목 끝의 `[필요: ...]`는 폰/에뮬레이터/외부 인프라 의존성.

### A. 전체 매트릭스 fresh 재검증
- 트리거: "전체 폰 다시", "모든 포맷 검증", "전체 PASS로 확인"
- 스코프: 30~40분.
- 이번 세션은 `zfold7_inner_split` + `tab_s9_tablet` subset만 최신 코드로 재캡처했다. `android-device-matrix-analysis.md`에는 이전 일반폰 landscape numeric rows가 병합돼 `overall=FAIL`로 남아 있을 수 있다. 전체 PASS 리포트가 필요하면 전체 matrix를 새로 돌린다.
- [필요: AVD 매트릭스 전체]

### B. push + PR 생성
- 트리거: "push", "PR 올려", "리뷰 받자"
- 스코프: 5분.
- 세 커밋(`bef5541`, `8d30b18`, `89df348`)을 origin에 push 후 PR description에 메모리 흡수 의도 + baseline 갱신 + 4슬롯 S22 비교 + 8 AVD 매트릭스 회귀 검증 요약을 담는다.
- [필요: github 접근만]

### C. 남은 dp 상수 재검토
- 트리거: "남은 상수도 비율대로", "S22UltraSizing 다음 단계", "전체 비율 정책 정리"
- 스코프: 중간~길게 (분석 + 결정 + 검증).
- 이번 세션에서 toolbar는 `ScaleY` 기준값으로 이동했다. 다음에는 `PortraitScientificDisplayHeightDp`, `MinimumKeyHeightDp`, `LcdResultMinimumPaddingDp` 같은 남은 상수가 어떤 것은 유지되어야 하고 어떤 것은 scaling 대상인지 항목별로 분류한다. 고정해야 하는 시각 굵기/radius/text glyph와 좌표/영역 scale을 섞지 않는 것이 핵심이다.
- [필요: 코드 분석만, 폰 불필요]

### D. ce-compound 학습 캡처
- 트리거: "학습 정리", "compound", "이번 교훈 남겨"
- 스코프: 10~20분.
- 이번에 발견한 함정("`Grid.RowDefinitions` 문자열 바인딩은 테스트/빌드를 통과해도 Android 런타임에서 실제 레이아웃을 깨뜨릴 수 있음", "VSM `RowDefinition.Height`에 `Auto`/`*`를 넣으면 XamlC가 막을 수 있음")을 [docs/solutions/](../solutions/)에 영구 학습으로 저장. `docs/agents/project-memory.md`에는 짧은 메모리를 이미 추가했다.
- [필요: 코드 분석만]

### E. pre-existing 무관 실패 3건 정리
- 트리거: "테스트 다 그린으로", "ThemeServiceStartupTests 고쳐"
- 스코프: 별도 조사 필요 (어디부터 깨졌는지 git log로 추적).
- `ScientificCalculator.Mobile.Tests.Services.ThemeServiceStartupTests` 3건. 이번 작업과 무관하지만 CI 신뢰성을 위해 정리. 우선순위 낮음.
- [필요: 코드 분석만]

## 컨텍스트 / 유의 사항

- "메모리 행을 별도 사이즈로 관리하지 않는다"는 정책이 [docs/agents/emulator-loop.md](emulator-loop.md) 11장에 박혀 있다. 다음에 누가 `PortraitMemoryRowHeightDp` 같은 상수를 만들려고 하면 그 SSOT 라인이 막아준다. 단계 2.1 회귀의 원인 분석도 같은 라인에 있다.
- Fold inner 세로 캡처는 Android system bar를 뺀 앱 영역에서 `width > height`가 될 수 있다. 이 때문에 단순 `width > height`로 landscape를 켜면 portrait-only Fold inner가 landscape toolbar를 표시한다. 현재는 `MainViewModel.SetViewportSize`에서 큰 화면 near-square ratio를 portrait로 유지한다.
- Fold/Tablet에서 split 패널을 끄더라도 계산기 폭을 600/720dp로 묶으면 큰 화면 정책 위반이다. 현재는 panel column만 `0`으로 닫고 계산기 shell은 `Fill`로 둔다.
- S22 Ultra baseline PNG는 [docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/)의 **기존 디렉터리를 덮어쓰는 방식**으로만 갱신한다. 새 datestamp 폴더를 만들지 않는다. 디렉터리명의 `2026-05-25`는 폴더 식별자일 뿐, 잠금 시점은 git log로 확인.
- baseline 비교 시 "동일/no-op/pixel identical" 주장은 [scripts/agent-loop/Compare-PngPair.ps1](../../scripts/agent-loop/Compare-PngPair.ps1)으로 숫자를 받아야 한다. 폰 상태바(시계/배터리)는 자연스럽게 다르므로 계산기 영역만 비교하려면 상하 시스템 바를 잘라낸 후 비교한다 (2026-05-26 세션에서 사용한 PowerShell `System.Drawing` crop 패턴 참고).

---

(updated: 2026-05-26, by Codex, commit pending — Fold/Tablet split 제거 및 subset 재캡처 PASS)
(updated: 2026-05-26, by Codex, commit pending — portrait toolbar S22 ScaleY 적용 및 lowend/S22 subset 재캡처 PASS)
(updated: 2026-05-26, by Codex, commit pending — lowend compact AVD 창모드 실행 및 최신 APK 설치/런치 완료)
(updated: 2026-05-26, by Codex, commit pending — 갤럭시 S22 Ultra 실기기 최신 Debug ARM64 설치/실행 완료)
(updated: 2026-05-26, by Codex, commit pending — 실기기 Galaxy S22 Ultra baseline PNG 18장/XML 7개 갱신 및 비교 보고서 작성)
