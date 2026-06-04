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
- 계산기 UI 디자인 용어는 `docs/agents/ui-layout-terminology.md`를 따른다. `테두리`, `LCD`, `간격`, `버튼`처럼 모호한 표현은 `Outer shell stroke`, `LCD outer frame`, `LCD stroke`, `Button body`, `A gap`, `C gap`, `Column gap` 등으로 구체화한 뒤 분석/수정한다.
- 사용자가 어떤 도구/에이전트 관련 항목을 "지우고 사용하지 않는다"고 정하면, "기본으로 쓰지 않음"처럼 약하게 남기지 말고 라우팅, 스킬 폴더, 템플릿, 보조 문구까지 검색해 제거한다.
- Fold inner 세로 캡처는 Android system bar를 뺀 앱 영역에서 `width > height`가 될 수 있다. Fold/Tablet 방향 판정은 단순 `width > height`가 아니라 near-square 큰 화면을 portrait로 남기는 ratio threshold를 둬야 하며, 검증은 `zfold7_inner_split` PNG에서 landscape toolbar가 뜨지 않는지 직접 확인한다.
- Fold/Tablet에서 split 패널을 금지한다는 말은 계산기를 폰 폭으로 letterbox하라는 뜻이 아니다. 큰 화면은 `LargeScreenHost`/`CalculatorShell`을 `Fill`로 두고, side panel column만 `0`으로 닫아 계산기 본체가 가용 폭을 써야 한다.
- MAUI `Grid.RowDefinitions`를 런타임 문자열 바인딩으로 바꾸는 방식은 빌드/일부 XAML 테스트를 통과해도 Android 실제 렌더링에서 LCD/키패드 배치가 크게 깨질 수 있다. `RowDefinition.Height`를 동적으로 바꿔야 하면 named `RowDefinition`을 두고 viewport 갱신 직후 code-behind에서 `GridLength`를 직접 적용한 뒤, 반드시 에뮬레이터 캡처로 확인한다. VSM `Setter`로 `Auto`/`*` 같은 `GridLength` 문자열을 넣는 방식도 XamlC 단계에서 막힐 수 있다.
- S22 기준 비율 적용을 세로 toolbar에만 넣으면 lowend landscape에서 `SCI` 행이 숫자키 대비 과대해질 수 있다. 가로모드의 `DisplayPanel` 높이, `SCI/DEG/HIST/MEMO/SET` toolbar 행 높이, 관련 font도 S22 기준값을 `ScaleY`로 적용해야 baseline 대비 세로 비율이 유지된다.
- 버튼 하단 기준은 shadow가 아니라 버튼 본체다. 다만 landscape grid row span이나 explicit gap row 구조를 바꾼 뒤 기존 shadow 보정용 음수 bottom margin을 그대로 두면 버튼 본체가 프레임에 잘릴 수 있으므로, 음수 margin은 재검증 없이 유지하지 말고 실제 캡처에서 0행 버튼 본체 하단을 확인한다.
- `MainPage.xaml.cs`에서 모드별 `RowDefinition.Height`를 직접 제어할 때는 `OnSizeAllocated`만 믿으면 안 된다. `SCI`/Basic 토글처럼 viewport 크기가 그대로인 상태에서 `IsPortraitScientificMode`가 바뀌면 row height가 stale 상태로 남아 패널이 겹칠 수 있으므로, 관련 `PropertyChanged`에서도 `ApplyCalculatorContentRows()`를 호출해야 한다.
- 수직 간격 용어: `A`는 프레임 상단↔LCD, 마지막 버튼 본체↔프레임 하단의 프레임 여백을 의미한다. `LCD` 하단↔첫 `SCI`/toolbar/button 행은 버튼 행 사이와 같은 `C` 계열로 본다. shadow는 간격 판정에서 제외한다.
- 계산기 버튼 행 높이 정책: 세로/가로, Basic/SCI 모드 모두에서 버튼 행 높이는 모드 안에서 동일해야 한다. SCI 모드라고 scientific 행, toolbar 행, keypad 행 높이를 따로 두지 않는다. 예외는 `=`처럼 명시적으로 여러 행을 span하는 버튼뿐이며, 간격은 모든 버튼 행 사이에서 동일한 `C`를 유지한다.
- 실기기 baseline 갱신 캡처는 전화/알림/시스템 팝업 오염 여부를 주요 PNG로 반드시 눈검사한다. 개인정보가 들어간 중간 산출물을 만들었으면 최종 baseline 재캡처 후 해당 임시 evidence/backup만 안전 범위 확인 후 삭제하고, 원본 baseline 백업은 보존한다.
- 회전 관련 레이아웃 수정은 첫 세로 화면만 보지 말고 반드시 `portrait → landscape → portrait` 복귀 캡처를 확인한다. MAUI에서 회전 직후 `Height`가 중간값인 상태로 row를 계산하면 버튼 행이 얇게 찌그러지는 stale layout 회귀가 생길 수 있다.
- `Capture-AndroidDeviceMatrix.ps1`는 기존 Debug x64 APK를 재사용할 수 있다. C#/XAML을 수정한 뒤 전체 매트릭스 판정에 쓰려면 먼저 Debug x64 APK를 명시적으로 재빌드하고 APK SHA-256/타임스탬프를 확인한다. 오래된 APK로 캡처하면 코드 수정 효과가 없는 같은 실패가 반복된다.
- 매트릭스 캡처에서 `Deploy-AndCapture.ps1`를 서브프로세스로 호출할 때는 현재 매트릭스가 추적 중인 `$serial`을 `-DeviceSerial`로 반드시 넘긴다. Fold/Tablet AVD처럼 `emulator-5554`와 `emulator-5556`가 잠시 함께 보이면 `-Target emulator`만으로는 캡처가 실패하고, 이후 파일 탐색이 같은 날짜 폴더의 오래된 PNG를 주워 stale 분석을 만들 수 있다.
- `adb -e`는 이 프로젝트에서 금지다. 매트릭스/visible 루프 중 두 개 이상의 에뮬레이터가 동시에 떠 있으면 `adb.exe: more than one emulator`가 반복되므로, 모든 ADB 호출은 `-s <serial>` 또는 스크립트의 `-DeviceSerial`로 대상 serial을 명시해야 한다. 자동 캡처/매트릭스는 시작 전 기존 emulator serial을 정리하고, 단일 visible 작업은 stale `DeviceMatrix_*` AVD를 자동 종료한 뒤에도 일반 emulator가 2대 이상이면 serial을 명시한다.
- portrait 버튼 행 계산은 `CalculatorContent.Height` 같은 자기 자신 row 합계에 의존하면 안 된다. 초기 Basic 화면에서 줄어든 row 합계를 다시 기준으로 삼아 버튼 본체가 4~16dp로 붕괴할 수 있으므로, 부모 host 가용 높이를 기준으로 계산하고 20dp 미만 키 높이는 레이아웃 붕괴로 FAIL 처리한다.
- Android 전체 사이즈 정책에서 영역/좌표/간격은 S22 기준 `scaleX`/`scaleY`를 따르되, 계산기 외곽/LCD/버튼 테두리, divider 선 굵기, corner radius, shadow offset/radius는 고정값이 아니라 `scaleUniform = min(scaleX, scaleY)`로 등방 스케일한다. `scaleX`와 `scaleY`를 따로 적용해 가로/세로 stroke/radius/shadow가 달라지면 실패다.
- 폰트 크기는 고정값으로 두면 안 된다. LCD 창/버튼/toolbar 컨트롤이 S22 기준보다 줄거나 커지면 해당 컨트롤의 스케일된 높이 비율에 맞춰 폰트 크기도 비례 증감해야 한다. 글자 glyph 자체를 가로로 찌그러뜨리는 것은 여전히 금지다. `Lcd_Result` 결과 폰트는 상하폭/결과 영역 높이가 좁아질 때만 줄이고, 좌우 폭 부족만으로는 줄이지 않는다.
- Android 매트릭스 `Overall: PASS`를 최종 승인으로 보고하지 않는다. 자동 게이트는 버튼 라벨 clipping을 놓칠 수 있으므로, 최종 보고 전 원본 PNG에서 high-risk 버킷(`lowend_compact`, `galaxy_s22_ultra_user`, `zfold7_outer_narrow`, `zfold7_inner_split`, `tab_s9_tablet`)을 직접 열어 버튼 본체 안에 모든 라벨이 들어오는지 확인한다. `device-zfold7-inner-split-basic-180125-current.png`처럼 버튼 텍스트가 잘리면 숫자 게이트가 PASS여도 FAIL이다.
- LCD 내부 비율 게이트인 `miniHistoryHeightOverLcdHeight` / `lcdResultTopOverLcdHeight` WARN/FAIL은 숫자만 보고하지 않는다. current 값이 baseline보다 낮으면 결과 폰트/미니히스토리 row scale이 작아 보이거나 `LcdDivider` 가로바가 위로 올라간 시각 증상일 수 있으므로, 원본 PNG에서 보이는 증상을 함께 검수/보고한다.
- Android evidence 폴더의 PNG는 최종 세트만 남긴다. 매트릭스 재시도 후 최종 보고 전에는 최신 `android-device-matrix-runlog.json`의 `portraitBasic`/`portraitSci`/`landscapeBasic`/`landscapeSci`에 기록된 PNG만 보존하고, 같은 날짜 폴더의 이전 PNG는 삭제한다. meta/json/xml/report는 기본 보존한다.
- Android 매트릭스 캡처 후에는 `android-device-matrix-report.md`뿐 아니라 `fail-list-YYYY-MM-DD.md`도 항상 만든다. 형식은 `docs/quality/ui-evidence/2026-06-02/fail-list-2026-06-02.md` 기준이며, 최종 게이트 집계, FAIL 클러스터별 PNG/현상 표, 클러스터 요약, 신규/기존 회귀 구분, evidence 절대경로를 포함한다. FAIL이 0건이어도 `FAIL 캡처 없음` 리포트를 남긴다.
- LCD 결과 글자가 잘려 보이는데 보이는 LCD glass 하단에는 여유가 있는 경우, 먼저 PNG와 uidump로 `Lcd_Result` bounds와 ink bounds를 비교한다. `Analyze-AndroidDeviceMatrix.ps1`의 `lcd` pad는 visible LCD 전체가 아니라 `Lcd_Result` bounds 기준이므로, 폰트 축소/글자 이동/LCD 창 크기 변경 전에 `LcdContent`/glass 내부 padding이 라벨 bounds를 불필요하게 짧게 만들었는지 확인한다.
- Android 매트릭스가 AVD 전환에서 오래 멈추면 앱/UI 문제로 추정하지 말고 먼저 `DeviceMatrix_*` raw `qemu-system-x86_64-headless.exe` 잔류, `adb devices` timeout/offline transport, AVD userdata storage full을 분리한다. `INSTALL_FAILED_INSUFFICIENT_STORAGE`는 해당 slug의 `userdata-qemu.img.qcow2`만 확인/정리하고 subset 재시도한다.
- `-FastMatrix`는 개발 루프용 빠른 매트릭스다. 캡처 수를 줄이지 않고 지원 기기별 4상태 캡처와 현재 Debug x64 APK 설치를 유지한다(`installSkipped=false`). 속도 개선은 같은 slug AVD 재사용/단일 slug keep-alive에서만 기대하고, full/multi-slug는 여러 AVD를 남기지 않는 순차 안전 모드가 기본이다. 최종 릴리즈 증거와 baseline 갱신은 cold matrix를 사용한다.

## 환경 / 도구 메모리

- Windows에서 Python은 기본적으로 `py` launcher를 사용한다.
- PowerShell 검증식에서 `Where-Object` 안의 명령 호출과 boolean 연산은 괄호로 감싼다.

## 메모리 관리 규칙

- 저장할 것: 사용자 선호, 반복 수정 요청, 안정적인 프로젝트 운영 규칙, 재발 가능한 실수, 검증 습관, 오래 유지될 환경 사실.
- 저장하지 않을 것: 임시 작업 상태, PR/issue/commit 번호, 일회성 캡처 결과, 실행 로그 요약, 비밀값, 토큰, 일주일 안에 stale 될 가능성이 큰 사실.
- 절차가 길거나 재사용 가치가 높으면 이 문서가 아니라 로컬 스킬 또는 `docs/solutions/`로 승격한다.
