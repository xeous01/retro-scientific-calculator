# 프로젝트 메모리

이 문서는 Codex/Claude가 로컬 파일로 공유하는 프로젝트 장기 메모리다. 새 세션이나 실질적인 작업을 시작할 때 관련 항목만 적용하고, 작업 중 발견한 오래 지속될 사실은 간결하게 갱신한다.

## 사용자 선호

- 리포트, 분석 문서, 자동 생성 `.md`/`.json` 요약, 시각 QA 보고서, 수정 계획, 캡처 분석, 출시 점검표는 사용자가 다른 언어를 명시하지 않는 한 한글로 작성한다.
- 설명은 실제 사용자에게 보이는 변화부터 말하고, 구현 세부 설명은 필요한 만큼만 붙인다.

## 프로젝트 운영 메모리

- 프로젝트 전용 규칙은 전역 지침보다 로컬 `AGENTS.md`, `CLAUDE.md`, `docs/agents/`, `.codex/skills/`, `.claude/skills/`에 둔다.
- Codex/Claude 공용 동작은 양쪽 파일과 양쪽 스킬을 함께 갱신해 행동을 맞춘다.
- 사용자가 "프로젝트 로컬 지침/스킬"이라고 하면 `AGENTS.md`, `CLAUDE.md`, `docs/agents/*.md`, `.codex/skills/`, `.claude/skills/`, `docs/agents/project-memory.md`, `docs/solutions/`, 라우팅 표 중 필요한 위치를 골라 Codex/Claude 동작을 맞추라는 뜻으로 해석한다.
- 전역 자동 메모리 캡처 원칙의 이 프로젝트 저장소는 이 문서, 로컬 `project-memory-loop` 스킬, `docs/solutions/`다.
- Codex/Claude의 지속 메모리 SSOT는 이 문서와 로컬 스킬이다.
- 메모리는 사용자가 명시적으로 "기억해"라고 말할 때만 쓰는 것이 아니다. 에이전트가 스스로 한 실수, 사용자가 바로잡은 표현/정책, 반복될 가능성이 있는 검증 누락을 발견하면 작업 마무리 전에 이 문서 또는 `docs/solutions/`에 남길지 판단한다.

## 반복 회귀 / 보호 동작

- 반복 회귀나 보호 동작을 발견하면 이 문서 또는 `docs/solutions/`에 검증 방법과 함께 남긴다.
- Android 화면 크기/캡처/설치 관련 보호 동작은 기존 `docs/agents/emulator-loop.md`와 Android 로컬 스킬을 우선한다.
- 사용자가 어떤 도구/에이전트 관련 항목을 "지우고 사용하지 않는다"고 정하면, "기본으로 쓰지 않음"처럼 약하게 남기지 말고 라우팅, 스킬 폴더, 템플릿, 보조 문구까지 검색해 제거한다.
- Fold inner 세로 캡처는 Android system bar를 뺀 앱 영역에서 `width > height`가 될 수 있다. Fold/Tablet 방향 판정은 단순 `width > height`가 아니라 near-square 큰 화면을 portrait로 남기는 ratio threshold를 둬야 하며, 검증은 `zfold7_inner_split` PNG에서 landscape toolbar가 뜨지 않는지 직접 확인한다.
- Fold/Tablet에서 split 패널을 금지한다는 말은 계산기를 폰 폭으로 letterbox하라는 뜻이 아니다. 큰 화면은 `LargeScreenHost`/`CalculatorShell`을 `Fill`로 두고, side panel column만 `0`으로 닫아 계산기 본체가 가용 폭을 써야 한다.
- MAUI `Grid.RowDefinitions`를 런타임 문자열 바인딩으로 바꾸는 방식은 빌드/일부 XAML 테스트를 통과해도 Android 실제 렌더링에서 LCD/키패드 배치가 크게 깨질 수 있다. `RowDefinition.Height`를 동적으로 바꿔야 하면 named `RowDefinition`을 두고 viewport 갱신 직후 code-behind에서 `GridLength`를 직접 적용한 뒤, 반드시 에뮬레이터 캡처로 확인한다. VSM `Setter`로 `Auto`/`*` 같은 `GridLength` 문자열을 넣는 방식도 XamlC 단계에서 막힐 수 있다.
- S22 기준 비율 적용을 세로 toolbar에만 넣으면 lowend landscape에서 `SCI` 행이 숫자키 대비 과대해질 수 있다. 가로모드의 `DisplayPanel` 높이, `SCI/DEG/HIST/MEMO/SET` toolbar 행 높이, 관련 font도 S22 기준값을 `ScaleY`로 적용해야 baseline 대비 세로 비율이 유지된다.
- 버튼 하단 기준은 shadow가 아니라 버튼 본체다. 다만 landscape grid row span이나 explicit gap row 구조를 바꾼 뒤 기존 shadow 보정용 음수 bottom margin을 그대로 두면 버튼 본체가 프레임에 잘릴 수 있으므로, 음수 margin은 재검증 없이 유지하지 말고 실제 캡처에서 0행 버튼 본체 하단을 확인한다.
- `MainPage.xaml.cs`에서 모드별 `RowDefinition.Height`를 직접 제어할 때는 `OnSizeAllocated`만 믿으면 안 된다. `SCI`/Basic 토글처럼 viewport 크기가 그대로인 상태에서 `IsPortraitScientificMode`가 바뀌면 row height가 stale 상태로 남아 패널이 겹칠 수 있으므로, 관련 `PropertyChanged`에서도 `ApplyCalculatorContentRows()`를 호출해야 한다.
- 수직 간격 용어: `A`는 프레임 상단↔LCD, 마지막 버튼 본체↔프레임 하단만 의미한다. `LCD` 하단↔`SCI`/toolbar 행 상단 사이 간격은 반드시 `C`로 본다. shadow는 간격 판정에서 제외한다.
- 계산기 버튼 행 높이 정책: 세로/가로, Basic/SCI 모드 모두에서 버튼 행 높이는 모드 안에서 동일해야 한다. SCI 모드라고 scientific 행, toolbar 행, keypad 행 높이를 따로 두지 않는다. 예외는 `=`처럼 명시적으로 여러 행을 span하는 버튼뿐이며, 간격은 모든 버튼 행 사이에서 동일한 `C`를 유지한다.
- 실기기 baseline 갱신 캡처는 전화/알림/시스템 팝업 오염 여부를 주요 PNG로 반드시 눈검사한다. 개인정보가 들어간 중간 산출물을 만들었으면 최종 baseline 재캡처 후 해당 임시 evidence/backup만 안전 범위 확인 후 삭제하고, 원본 baseline 백업은 보존한다.
- 회전 관련 레이아웃 수정은 첫 세로 화면만 보지 말고 반드시 `portrait → landscape → portrait` 복귀 캡처를 확인한다. MAUI에서 회전 직후 `Height`가 중간값인 상태로 row를 계산하면 버튼 행이 얇게 찌그러지는 stale layout 회귀가 생길 수 있다.

## 환경 / 도구 메모리

- Windows에서 Python은 기본적으로 `py` launcher를 사용한다.
- PowerShell 검증식에서 `Where-Object` 안의 명령 호출과 boolean 연산은 괄호로 감싼다.

## 메모리 관리 규칙

- 저장할 것: 사용자 선호, 반복 수정 요청, 안정적인 프로젝트 운영 규칙, 재발 가능한 실수, 검증 습관, 오래 유지될 환경 사실.
- 저장하지 않을 것: 임시 작업 상태, PR/issue/commit 번호, 일회성 캡처 결과, 실행 로그 요약, 비밀값, 토큰, 일주일 안에 stale 될 가능성이 큰 사실.
- 절차가 길거나 재사용 가치가 높으면 이 문서가 아니라 로컬 스킬 또는 `docs/solutions/`로 승격한다.
