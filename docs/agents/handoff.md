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

2026-05-26 Claude 세션: 단계 2.1(메모리 행 별도 dp 관리) 회귀 원인을 격리 실험 + revert 캡처 비교로 추적한 끝에, "메모리 행만 따로 사이즈 관리할 필요 자체가 없다"는 디자인 의도에 맞춰 `PortraitMemoryPanel`을 통째로 제거하고 메모리 4버튼을 `KeypadGrid`의 Row 0으로 흡수. KeypadGrid를 7행 균등 분배로 만들어 메모리+키패드 모든 행이 자동 동일 높이가 되도록 했다. 갤럭시 S22 Ultra 실기기에서 4슬롯(basic/sci × portrait/landscape) baseline을 새 캡처로 잠금 갱신했고, `BaselineSnapshot.json`/`MainPageXamlTests`도 같이 갱신. 마지막으로 두 SSOT 정책(baseline 갱신 흐름 + 메모리 행 흡수 금지) 명문화.

## 현재 상태

- 브랜치: `feat/observability-smoke` (push 안 됨, 로컬 only)
- 최근 커밋:
  - `8d30b18` docs(agents): baseline 갱신 흐름 + 메모리 행 흡수 정책 SSOT 명문화
  - `bef5541` refactor(layout): 타기종 적용 준비 완료(메모리 버튼 별도 관리 안함)
- 워킹 트리: 깨끗 (untracked는 `.claude/` 로컬 부산물과 `docs/quality/ui-evidence/2026-05-25/` 시점 자료뿐)
- 디바이스 상태:
  - 갤럭시 S22 Ultra (`R5CT21P7QQA`): 새 빌드(메모리 흡수 후) 설치됨. 회전 설정 원상 복구됨. **사용자가 분리했을 수 있음** — 다음 세션은 `adb devices`로 먼저 확인.
  - AVD `DeviceMatrix_galaxy_s22_ultra_user`(`emulator-5554`): 켜진 상태로 두고 세션 끝. 필요 없으면 `adb -s emulator-5554 emu kill`로 종료. AVD 부팅에는 `ANDROID_AVD_HOME=E:\workspace\TEST\.android-device-matrix` 환경변수 필요.
- 단위 테스트: 213/216 통과. 실패 3건은 무관한 `ThemeServiceStartupTests` pre-existing.

## 백로그 (다음에 할 수 있는 일)

각 항목 끝의 `[필요: ...]`는 폰/에뮬레이터/외부 인프라 의존성.

### A. 다른 AVD 폼팩터 회귀 확인
- 트리거: "다른 폰에서도 확인", "전체 폰", "매트릭스 회귀", "Fold/Tablet/Pixel 확인"
- 스코프: 약 10~30분 (DeviceMatrix AVD 다수 부팅 + 캡처). [scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1](../../scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1) 사용.
- 목적: 메모리 흡수 리팩토링이 Fold/Tablet/Pixel/Lowend 등 다른 화면 사이즈에서도 깨지지 않는지 확인. S22 Ultra 기준 non-uniform scale 정책이 새 7행 균등 분배를 자연스럽게 따라가야 한다.
- [필요: AVD만, 폰 불필요]

### B. push + PR 생성
- 트리거: "push", "PR 올려", "리뷰 받자"
- 스코프: 5분.
- 두 커밋(`bef5541`, `8d30b18`)을 origin에 push 후 PR description에 메모리 흡수 의도 + baseline 갱신 + 4슬롯 PNG 비교 요약을 담는다.
- [필요: github 접근만]

### C. 단계 2~6 재계획
- 트리거: "단계 2~6 어떻게 할까", "남은 dp 상수 어떻게", "S22UltraSizing 다음 단계"
- 스코프: 길게 (분석 + 결정 + 새 계획 문서).
- 이번 깨달음("일을 더하는 게 아니라 빼는 게 답") 때문에 원래 계획된 `PortraitScientificDisplayHeightDp = 208`, `ToolbarHeightDp = 48`, `MinimumKeyHeightDp = 44`, `LcdResultMinimumPaddingDp = 8` 같은 상수들도 같은 방식("별도 dp 강제 대신 부모 비율 분배에 맡기기")으로 흡수 가능한지 항목별 재검토. 어떤 상수는 흡수 불가능(LCD 208은 의미 있는 고정 사이즈)이고 어떤 건 흡수 가능할 수 있다.
- [필요: 코드 분석만, 폰 불필요]

### D. ce-compound 학습 캡처
- 트리거: "학습 정리", "compound", "이번 교훈 남겨"
- 스코프: 10~20분.
- 이번에 발견한 함정("부모 RowDefinitions가 슬롯 높이를 강제하는 자식 Grid에 추가로 `HeightRequest` 박으면 자식 측정 어긋남")을 [docs/solutions/](../solutions/)에 영구 학습으로 저장. 세션 중에 만들었다가 방향 전환으로 지운 분석 문서를 더 짧고 결론 중심으로 다시 만든다. SSOT(`docs/agents/emulator-loop.md`)에는 이미 정책 한 줄이 박혀 있어서 중복 위험은 낮지만 docs/solutions/는 "왜 그 정책이 생겼는지"의 사례 보존 역할.
- [필요: 코드 분석만]

### E. pre-existing 무관 실패 3건 정리
- 트리거: "테스트 다 그린으로", "ThemeServiceStartupTests 고쳐"
- 스코프: 별도 조사 필요 (어디부터 깨졌는지 git log로 추적).
- `ScientificCalculator.Mobile.Tests.Services.ThemeServiceStartupTests` 3건. 이번 작업과 무관하지만 CI 신뢰성을 위해 정리. 우선순위 낮음.
- [필요: 코드 분석만]

## 컨텍스트 / 유의 사항

- "메모리 행을 별도 사이즈로 관리하지 않는다"는 정책이 [docs/agents/emulator-loop.md](emulator-loop.md) 11장에 박혀 있다. 다음에 누가 `PortraitMemoryRowHeightDp` 같은 상수를 만들려고 하면 그 SSOT 라인이 막아준다. 단계 2.1 회귀의 원인 분석도 같은 라인에 있다.
- S22 Ultra baseline PNG는 [docs/quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/](../quality/ui-baseline/galaxy-s22-ultra-user-2026-05-25/)의 **기존 디렉터리를 덮어쓰는 방식**으로만 갱신한다. 새 datestamp 폴더를 만들지 않는다. 디렉터리명의 `2026-05-25`는 폴더 식별자일 뿐, 잠금 시점은 git log로 확인.
- baseline 비교 시 "동일/no-op/pixel identical" 주장은 [scripts/agent-loop/Compare-PngPair.ps1](../../scripts/agent-loop/Compare-PngPair.ps1)으로 숫자를 받아야 한다. 폰 상태바(시계/배터리)는 자연스럽게 다르므로 계산기 영역만 비교하려면 상하 시스템 바를 잘라낸 후 비교한다 (2026-05-26 세션에서 사용한 PowerShell `System.Drawing` crop 패턴 참고).

---

(updated: 2026-05-26, by Claude, commit pending)
