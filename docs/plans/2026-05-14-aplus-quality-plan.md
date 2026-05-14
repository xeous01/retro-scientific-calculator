---
title: Retro Scientific Calculator — A+ 완성도 플랜 (v2)
type: quality-plan
status: active
date: 2026-05-14
target-runner: codex
---

# Retro Scientific Calculator — A+ 완성도 플랜 (v2)

## 이 문서를 사용하는 방법 (codex 안내)

- 이 플랜은 **10단계 마일스톤(M0 → M5)** 으로 구성된다. **반드시 위에서부터 순서대로** 진행한다.
- **한 번에 한 마일스톤만** 작업한다. 마일스톤 시작 시 그 마일스톤의 `Goal`, `작업`, `Critical Files`, `Exit Gate`만 컨텍스트에 올린다.
- 각 마일스톤 = **별도 브랜치 + PR**. 브랜치명 규칙: `feat/m{번호}-{slug}` (예: `feat/m1-theme-i18n`, `feat/m2a-service-layer`).
- 마일스톤 종료 = 그 마일스톤의 **Exit Gate를 모두 통과한 상태**. 통과 못 하면 다음 마일스톤으로 넘어가지 않는다.
- 공통 종료 조건(전 마일스톤 공통, 매번 반복):
  1. `dotnet test ScientificCalculator.sln` 통과
  2. Android Release 빌드 통과
  3. 갤럭시 ARM64 signed APK 퍼블리시(`bin/Release/net9.0-android/android-arm64/*-Signed.apk` 경로 확인)
  4. Android 에뮬레이터에서 영향받은 화면을 가로/세로 모두 확인
- "비기능 원칙"은 **모든 마일스톤에 항상 적용된다**. 그 마일스톤 작업 항목에 없어도 위반하면 안 된다.
- Plan 안의 다른 마일스톤 작업을 **앞당겨서 끌어오지 않는다**. 의존성이 있으면 멈추고 그 마일스톤을 먼저 끝낸다.
- 의문이 생기면: 코드를 읽어 답을 찾는다. 그래도 모호하면 작업을 멈추고 보고한다.

---

## Context

현재 앱은 영역별로 **수학 엔진 A−, 메인 UX B+, Pro 도구 C−, 접근성·다국어 D**의 불균형 상태입니다. 또한 미커밋 `feat/premium-calculator-upgrade` 스파이크에는 신규 static 서비스 3종(`AppThemeService`, `PremiumStateService`, `HistoryExportService`)이 포함되어 있어 A+ 플랜의 "신규 static 금지 / DI 서비스화" 원칙과 충돌합니다.

이 플랜은 **모든 평가 영역을 A+로** 끌어올리되, v1 플랜의 약점인 (1) 같은 화면 두 번 만지는 마일스톤 충돌, (2) 한 마일스톤에 앱 하나 분량 끼워넣기, (3) 접근성 후순위 배치를 모두 해소합니다.

### 사용자 결정 사항
- 아키텍처: **전면 MVVM 전환** (점진적, M2A→M2B→M2C)
- Pro 깊이: **전문가 수준까지** (M3A 단위, M3B 통계, M3C 그래프 분리)
- 진행 단위: **10단계 마일스톤** (M0 정리, M1 토대, M2 MVVM 3분할, M3 Pro 3분할, M4 a11y/성능/안정성, M5 데드코드/테스트)
- M0 spike 처리: **커밋 후 재설계** — `spike/premium-calculator`에 미커밋 변경을 그대로 보존, 본 플랜은 정상 베이스에서 시작

---

## 비기능 원칙 (전 마일스톤 공통)

- 각 마일스톤 종료 시: `dotnet test` 통과 + Android Release 빌드 + 갤럭시 ARM64 APK 퍼블리시 + 에뮬레이터 가로/세로 확인
- 사용자 노출 텍스트(XAML Text/Title/Placeholder, 코드의 DisplayAlert/Prompt 문자열)는 모두 `AppResources.{resx,ko.resx}` 등록. 코드 식별자·로그·테스트명·내부 상수는 범위 외
- 신규 서비스는 **인터페이스 + DI 등록** 형태로만 추가 (`Add{Singleton,Transient}`). 신규 static 금지
- 코드비하인드는 **이벤트 핸들러 1줄 위임만 허용** — 로직은 ViewModel/Service
- **a11y는 각 마일스톤에 분산 포함** — 마일스톤이 다루는 화면/컨트롤은 그 안에서 `AutomationId` + `SemanticProperties` 완료
- Core 로직 변경은 테스트 선행 (RED→GREEN)

---

## Milestone 0 — 스파이크 정리 + A+ 플랜 베이스라인

**Goal:** 깨끗한 출발점 확보. spike 코드는 보존하되 본 라인에서 격리.

### 작업
- 현재 작업 트리의 미커밋 변경 전체를 `spike/premium-calculator` 브랜치에 단일 커밋으로 저장 (메시지: `spike: premium calculator surface exploration`)
- 본 플랜이 시작될 베이스 브랜치 결정 후 spike 변경 되돌리기 (`git switch <base> && git restore .`)
- `docs/plans/2026-05-14-aplus-quality-plan.md`(이 문서)가 커밋되어 있는지 확인
- spike에서 살릴 **아이디어 목록**만 추출(설정 페이지 IA, Pro 기능 이름, 테마 4종 명명) → 본 플랜 부록 A에 채워넣기

### Critical Files
- `spike/premium-calculator` (브랜치 신설, 본 라인에는 영향 없음)
- `docs/plans/2026-05-14-aplus-quality-plan.md` (이 문서)

### Exit Gate
- 현재 브랜치 `git status` clean
- `spike/premium-calculator`에서 spike 산출물 빌드 가능 (참조용)
- `dotnet test`·Android Release 빌드 통과(baseline 측정값 기록)

---

## Milestone 1 — DI 기반 Theme/i18n 토대

**Goal:** 이후 모든 마일스톤이 올라탈 인프라. 화면 자체는 거의 안 만짐(공통 리소스 + 서비스 + 최소 사용처).

### 1.1 ResourceDictionary 머지 구조
- `Resources/Themes/CasioGreen.xaml` (현재 색상 이전), `PureDark.xaml`, `SolarLight.xaml`, `Sepia.xaml`
- `App.xaml`은 머지 사전 슬롯 + Style 정의만. 색상은 모두 `DynamicResource` 키로:
  `KeyBackground`, `DisplayBackground`, `DisplayText`, `OperatorKey`, `AccentKey`, `EqualKey`, `ToolbarKey`, `ScientificKey`, `PageBackground`, `PanelBackground`, `HistoryRowBackground`, `HistoryDivider`

### 1.2 ThemeService (인터페이스 + DI)
- `Services/IThemeService.cs` (`CurrentTheme`, `ApplyTheme(CalculatorTheme)`, `ThemeChanged` 이벤트)
- `Services/ThemeService.cs` — `Application.Current.Resources.MergedDictionaries` 교체, `Preferences` 영속화
- 기존 `AppThemeService.cs` (static) **삭제**

### 1.3 i18n 토대 — 핵심 키만
한 번에 60개가 아니라 **공통/Main/Settings에 한정**해 ~25개로 시작:
- 공통: `Action_OK`, `Action_Cancel`, `Action_Save`, `Action_Clear`, `Action_Close`
- Main: `Toolbar_Sci/Sci_Plus/Deg/Rad/Hist/Memo/Set`, `Confirm_ClearHistory_{Title,Body}`, `Memo_{Title,Placeholder,CurrentTitle}`
- Settings: `Settings_{Title,Haptic,Sound,Theme,Theme_Hint,PrivacyPolicy,Version}`

Tools/Errors 키는 해당 마일스톤(M3A/B/C)에서 추가.

### 1.4 TranslateExtension
- `Markup/TranslateExtension.cs` — `Text="{loc:Translate Toolbar_Sci}"` 마크업
- `MauiProgram.cs`에 DI 등록 추가(`IThemeService`, `IStringLocalizer` 또는 자체 `ILocalizationService`)

### 1.5 적용 범위
- M1에서는 **테마 컨트롤 자체와 설정 페이지만** 실제 사용 전환 (인프라 검증용)
- 메인 화면·Tools 페이지의 광범위한 전환은 M2B/M2C/M3에서 그 화면을 만질 때 같이

### a11y (M1 분담)
- 설정 페이지 컨트롤에 `AutomationId` + `SemanticProperties.Description` 부여(테마 Picker, 햅틱 스위치 등)

### Critical Files
- `src/ScientificCalculator.Mobile/App.xaml` (구조 분할)
- `src/ScientificCalculator.Mobile/Resources/Themes/*.xaml` (4 신규)
- `src/ScientificCalculator.Mobile/Services/IThemeService.cs`, `ThemeService.cs` (신규/교체)
- `src/ScientificCalculator.Mobile/Services/ILocalizationService.cs`, `LocalizationService.cs` (신규)
- `src/ScientificCalculator.Mobile/Markup/TranslateExtension.cs` (신규)
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.{resx,ko.resx}` (~25키)
- `src/ScientificCalculator.Mobile/MauiProgram.cs` (DI)

### Exit Gate
- 설정 페이지에서 4테마 전환 시 **설정 페이지 색상 즉시 변경**
- 시스템 언어 한국어/영어 변경 → 설정 페이지·테마 컨트롤 즉시 반영
- 메인 화면은 미변경(다음 마일스톤 책임)
- 설정 페이지 TalkBack: 4개 주요 컨트롤 음성 안내 확인

---

## Milestone 2A — 서비스 계층 + 테스트 프로젝트

**Goal:** MVVM 전환의 의존성 그래프 먼저 완성. 화면 코드는 아직 안 만짐.

### 2A.1 패키지
- `CommunityToolkit.Mvvm` 추가
- `tests/ScientificCalculator.Mobile.Tests/` 프로젝트 신설 (xUnit, NSubstitute 또는 Moq)

### 2A.2 서비스 인터페이스 + 구현
- `Services/INavigationService.cs` — Shell 추상화
- `Services/IDialogService.cs` — `AlertAsync`, `PromptAsync`, `ConfirmAsync` (i18n 키 인자로)
- `Services/IHistoryRepository.cs` — 비동기, 디바운스 저장, JSON 직렬화 캡슐화. 기존 `HistoryStore.cs` 흡수
- `Services/IDisplayFormatter.cs` — `FormatForDisplay`, `GetResultFontSize`. 현재 `MainPage.xaml.cs` 정적 메서드 이동
- `Services/IResponsiveLayoutService.cs` — 가로/세로 결정 로직 (실제 Grid 재구성은 M2B의 VSM으로 대체될 예정이지만, 인터페이스는 미리 정의)
- `Services/ICalculatorEngineFactory.cs` — `StandardCalculatorEngine` 신규 인스턴스 발급(테스트 격리용)
- `Services/IHapticService.cs`, `IHistoryExportService.cs` — 기존 static 교체

### 2A.3 DI 등록
- `MauiProgram.cs`에서 위 인터페이스 모두 등록
- 기존 static 서비스(`HapticService`, `HistoryExportService`, `PremiumStateService`) **인터페이스 전환 후 본체 삭제**

### a11y (M2A 분담)
- 없음(코드 인프라). 단, `AutomationId` 명명 규약 문서를 `docs/quality/accessibility.md`에 정의

### Critical Files
- `src/ScientificCalculator.Mobile/Services/I{Navigation,Dialog,HistoryRepository,DisplayFormatter,ResponsiveLayout,CalculatorEngineFactory,Haptic,HistoryExport}Service.cs` + 구현 (신규)
- `src/ScientificCalculator.Mobile/MauiProgram.cs`
- `tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj` (신규)
- 기존 static 3종 제거

### Exit Gate
- 앱 빌드·실행 시 외관/동작 동일(서비스 교체는 호출부에서 옛 static 호출을 새 서비스 호출로 직대체)
- 새 테스트 프로젝트가 `dotnet test`에 포함되어 실행됨(최소 5개 sanity 테스트)

---

## Milestone 2B — MainPage MVVM 전환

**Goal:** 평가에서 가장 무거웠던 `MainPage.xaml.cs` 640줄을 ViewModel로 이전. 두 단계 gate로 안전 진행.

### 2B.1 MainViewModel 신설
- `ViewModels/MainViewModel.cs` ([ObservableProperty], [RelayCommand])
- 상태: `Expression`, `Display`, `MiniHistoryPreview`, `ExpandedHistory`, `IsScientificMode`, `AngleMode`, `IsLandscape`, `CurrentMemo`, `HasMemo`
- 명령: `PressKeyCommand(string)`, `ApplyCommand`, `ClearCommand`, `BackspaceCommand`, `ToggleScientificCommand`, `ToggleAngleCommand`, `OpenSettingsCommand`, `OpenHistoryCommand`, `EditMemoCommand`, `UseHistoryEntryCommand(StandardHistoryEntry)`, `DeleteHistoryEntryCommand(StandardHistoryEntry)`, `EditHistoryNoteCommand(StandardHistoryEntry)`, `ClearHistoryCommand`

### 2B.2 MainPage.xaml 전환
- 30개 키 버튼: `Clicked` → `Command="{Binding PressKeyCommand}" CommandParameter="..."`
- 키 누르기 시각/햅틱: `Behaviors/CalculatorKeyAnimationBehavior.cs` 신설 (Behavior 부착)
- 히스토리 항목 GestureRecognizer는 CommandParameter Binding으로
- `ExpressionEntry` Text는 `TwoWay` Binding

### 2B.3 가로/세로 처리 — VSM으로 교체
- 현재 `OnSizeAllocated`의 Grid 재구성 코드 제거
- `VisualStateManager` 그룹 `Orientation` (`Portrait`/`Landscape`)으로 Grid Row/Column Definitions 전환
- 깜빡임·재할당 비용 해소

### 2B.4 i18n 적용 확대
- 메인 화면 사용자 노출 텍스트 전부 M1에서 추가한 키로 교체. 부족한 키는 이 마일스톤에서 추가

### a11y (M2B 분담)
- 메인 30개 키 전체 `AutomationId="Key_0"` ~ `Key_Equals` + `SemanticProperties.Description="{loc:Translate A11y_Key_0}"`
- 히스토리 항목에 `SemanticProperties.Description` (식 + 결과 합성)
- 최소 터치 48dp 검증 (현재 34dp 키 상향)

### 2B.5 단계별 Gate
- **중간 gate**: `MainPage.xaml.cs` ≤ 120줄 + 모든 키가 Binding으로 동작 + 모든 단위 테스트 통과
- **최종 gate**: `MainPage.xaml.cs` ≤ 30줄

### Critical Files
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs` (신규)
- `src/ScientificCalculator.Mobile/Views/Behaviors/CalculatorKeyAnimationBehavior.cs` (신규)
- `src/ScientificCalculator.Mobile/MainPage.xaml` (Binding, VSM)
- `src/ScientificCalculator.Mobile/MainPage.xaml.cs` (대폭 축소)
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs` (≥ 15 케이스)

### Exit Gate
- `MainPage.xaml.cs` ≤ 30줄
- `MainViewModel` 단위 테스트: 입력/지우기/계산/히스토리/메모/스키 모드/각도 모드/회전 15+ 케이스
- TalkBack으로 1+2=3 입력 가능
- 회전 시 깜빡임 없음(VSM 효과)

---

## Milestone 2C — Tool 페이지 MVVM 전환

**Goal:** 4개 부수 페이지(Settings, UnitConverter, Statistics, Graph)를 MVVM로. 기능 확장은 아직 안 함(M3에서).

### 작업
- `ViewModels/{Settings,UnitConverter,Statistics,Graph}ViewModel.cs`
- 각 페이지 XAML Binding 전환, 코드비하인드 ≤ 30줄
- 영어 하드코딩 문자열을 AppResources로 이동 (이 페이지들에서 추가 ~15키)

### a11y (M2C 분담)
- 4개 페이지의 모든 입력/버튼에 `AutomationId` + `SemanticProperties`

### Critical Files
- `src/ScientificCalculator.Mobile/ViewModels/*.cs` (4 신규)
- `src/ScientificCalculator.Mobile/Pages/*.xaml(.cs)` (4 페이지)
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/*Tests.cs` (페이지당 ≥ 5 케이스)

### Exit Gate
- 모든 페이지 코드비하인드 ≤ 30줄
- 모든 페이지가 i18n 키로 표시
- 4 ViewModel 합산 테스트 ≥ 20 케이스
- 4 페이지 TalkBack 음성 안내 정상

---

## Milestone 3A — Unit Converter 전문가화

**Goal:** ConvertPad·Unit Converter 시장 상위권 수준 단위 깊이.

### 3A.1 카테고리·단위 확장 (`src/Calculator.Core/UnitConverter.cs`)
- Length(12), Weight(8), Temperature(4), Area(8, 평 포함), Volume(12), Time(10), Speed(6), Data(SI/IEC 분리 12), Pressure(6), Energy(6), Frequency(4), Angle(4) — **카테고리 12, 총 단위 ~90**
- 각 단위 한국어 라벨 키 (`Unit_Length_Meter` = "미터 (m)")

### 3A.2 UI 강화
- 즐겨찾기 페어 5개 핀 + 최근 변환 5개
- 입력 즉시 변환(타이핑 디바운스 100ms)
- 카테고리 변경 시 마지막 단위 페어 기억

### 3A.3 테스트
- 단위 왕복 50쌍: `Convert(Convert(v, A, B), B, A) ≈ v`
- 카테고리당 최소 2 테스트
- 평·acre·°F 등 경계값

### a11y (M3A 분담)
- 카테고리 Picker, From/To Picker, 입력 필드, 즐겨찾기 핀 각각 `SemanticProperties`

### Critical Files
- `src/Calculator.Core/UnitConverter.cs` (대폭 확장)
- `src/Calculator.Core/UnitCategory.cs` (분리)
- `src/ScientificCalculator.Mobile/Pages/UnitConverterPage.xaml(.cs)`
- `src/ScientificCalculator.Mobile/ViewModels/UnitConverterViewModel.cs`
- `tests/Calculator.Core.Tests/UnitConverterTests.cs` (확장)

### Exit Gate
- 카테고리 12, 단위 90+, 모두 한국어 라벨
- 즐겨찾기 영속화
- 단위 변환 테스트 ≥ 60 케이스

---

## Milestone 3B — Statistics 전문가화

**Goal:** 1변수 13지표 + 2변수 회귀.

### 3B.1 StatisticsEngine 확장
- 추가: Q1, Q3, IQR, Mode, Range, SampleVariance, SampleStdDev, StandardError, Skewness, Kurtosis
- 신규 파일 `LinearRegression.cs` — 기울기, 절편, R², Pearson r

### 3B.2 UI
- 1변수/2변수 탭
- 2변수: x·y 페어 입력, 회귀 결과 표 + 미니 산점도(M3C 그래프 인프라 의존 → M3B는 결과 수치만, 산점도는 M3C에서 추가)
- 결과 클립보드 복사

### 3B.3 테스트
- Anscombe's quartet 일부 데이터셋으로 R² 검증
- 사분위수 보간 방법(Tukey의 hinges) 명시 + 테스트
- 빈 입력·단일 값·동일 값 시리즈 등 경계

### a11y (M3B 분담)
- 입력 그리드, 탭, 결과 표 각 셀 `SemanticProperties`

### Critical Files
- `src/Calculator.Core/StatisticsEngine.cs`
- `src/Calculator.Core/LinearRegression.cs` (신규)
- `src/ScientificCalculator.Mobile/Pages/StatisticsPage.xaml(.cs)`
- `src/ScientificCalculator.Mobile/ViewModels/StatisticsViewModel.cs`
- `tests/Calculator.Core.Tests/StatisticsEngineTests.cs` (확장, ≥ 25 케이스)
- `tests/Calculator.Core.Tests/LinearRegressionTests.cs` (신규)

### Exit Gate
- 1변수 13지표 표시
- 2변수 회귀(기울기·절편·R²·Pearson r) 정확
- 통계 테스트 ≥ 35 케이스

---

## Milestone 3C — Graph 전문가화 (마지막 마일스톤 전 가장 무거움)

**Goal:** 다중 함수, 팬/줌, 트레이스, PNG 저장.

### 3C.0 Parser/Evaluator 정리 (선행)
- 현재 `Calculator.Core/ExpressionParser.cs`(별도, double)와 `StandardCalculatorEngine` 내부 `ExpressionParser`(decimal) **중복 문제 해결**
- `x` 변수 치환을 첫 클래스 지원으로 — `IExpressionEvaluator.Evaluate(string expr, IReadOnlyDictionary<string, decimal> vars)`
- 도메인 에러(예: `1/0`, `√(-1)`, `tan(90°)`)는 `null` 또는 `decimal.NaN`로 반환해 그래프가 discontinuity로 처리

### 3C.1 그래프 기능
- 다중 함수 최대 4개 (색상 자동 할당, 토글)
- 핀치 줌(`PinchGestureRecognizer`), 팬(`PanGestureRecognizer`)
- 격자·축 라벨·축 0선 강조
- 트레이스 모드: 손가락 끌면 (x, f(x)) 실시간 라벨
- discontinuity 처리(`tan(x)` 같은 케이스에서 선 연결 안 함)
- PNG 저장 및 공유(`Microsoft.Maui.Graphics` → `Stream` → 임시파일 → `Share.RequestAsync`)
- M3B의 산점도가 이 인프라 위에 추가됨

### 3C.2 테스트
- `GraphSeriesGenerator`: 정상/discontinuity/도메인 에러 케이스
- `IExpressionEvaluator`: `x` 치환 ≥ 15 케이스
- 좌표 변환 함수(world ↔ screen) 단위 테스트

### a11y (M3C 분담)
- 그래프 캔버스에 `SemanticProperties.Description` 동적(현재 함수·범위 안내)
- 컨트롤 버튼 a11y

### Critical Files
- `src/Calculator.Core/IExpressionEvaluator.cs`, `ExpressionEvaluator.cs` (정리·통합)
- `src/Calculator.Core/GraphSeriesGenerator.cs`
- `src/ScientificCalculator.Mobile/Pages/GraphPage.xaml(.cs)`
- `src/ScientificCalculator.Mobile/Pages/GraphDrawable.cs`
- `src/ScientificCalculator.Mobile/Services/IGraphExportService.cs`, `GraphExportService.cs` (신규)
- `src/ScientificCalculator.Mobile/ViewModels/GraphViewModel.cs`
- `tests/Calculator.Core.Tests/{GraphSeriesGenerator,ExpressionEvaluator}Tests.cs`

### Exit Gate
- 다중 함수, 핀치, 팬, 트레이스, PNG 공유 모두 동작
- Parser 중복 해소
- 신규 테스트 ≥ 20 케이스

---

## Milestone 4 — 글로벌 a11y 검증 + 성능 + 안정성

**Goal:** 각 마일스톤에서 분담한 a11y의 최종 시나리오 검증 + 성능 가드레일 + 글로벌 예외 처리.

### 4.1 a11y 통합 검증
- TalkBack 시나리오 시트 작성·실행:
  1. 앱 시작 → 메인 → 1+2=3
  2. 가로 회전 → 동일 계산
  3. 히스토리 펼침 → 첫 항목 음성 → 메모 편집
  4. 설정 → 테마 변경 → 메인 색상 변경 안내
  5. 단위 변환 → m → ft
  6. 통계 입력 → 결과 표 음성 안내
  7. 그래프 → 함수 변경 → PNG 공유
- 시스템 폰트 200%·150%에서 레이아웃 깨짐 0건
- `FontAutoScalingEnabled="True"` 적용 점검

### 4.2 성능
- `RefreshHistory()` 디바운스(16ms) — 매 키 입력 ToList 제거
- `IHistoryRepository.SaveAsync` 디바운스(500ms) + `SemaphoreSlim` 동시성 가드
- 콜드 스타트 측정(저가 ARM64 에뮬레이터) — 목표 < 1.5s
- 키 입력 → 결과 표시 < 16ms 측정
- 히스토리 200건 시 UI 정상

### 4.3 안정성
- `Application.Current.UnhandledException` 글로벌 핸들러
- `ICrashLogService` (인터페이스 + 로컬 파일 로그, 외부 SDK 무)
- 예외 메시지 정책 통일: `Errors_DivideByZero`, `Errors_DomainError`, `Errors_Overflow`, `Errors_Generic` (i18n 키)
- 그래프·통계·단위 에러는 페이지 내 인라인 라벨로 표시(Alert 폭주 방지)

### Critical Files
- `src/ScientificCalculator.Mobile/App.xaml.cs`
- `src/ScientificCalculator.Mobile/Services/ICrashLogService.cs`, `CrashLogService.cs` (신규)
- `src/ScientificCalculator.Mobile/Services/IHistoryRepository.cs` (디바운스 보강)
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.{resx,ko.resx}` (Errors_* 키)
- `docs/quality/accessibility-scenarios.md` (TalkBack 시트, 신규)
- `docs/quality/performance-baseline.md` (성능 측정 기록, 신규)

### Exit Gate
- TalkBack 시나리오 7개 모두 통과
- 폰트 200%·150% 레이아웃 깨짐 0건
- 키 200회 연타 후 메모리/UI 정상
- 의도 크래시 후 다음 실행에서 로그 파일 존재

---

## Milestone 5 — 데드코드 정리 + 테스트 강화 + 최종 검증

**Goal:** A+의 마지막 1%. 위생 + 회귀 안전망.

### 5.1 데드코드 정리
- `src/ScientificCalculator.Mobile/SevenSegmentDisplay.cs` (250줄) — 사용처 0 확인. **삭제** (메인 화면이 이미 카시오 룩 충분). 만약 시각 비교에서 더 낫다고 판단되면 메인 결과 디스플레이에 통합 후 보존
- `src/Calculator.Core/ExpressionParser.cs` (별도) — M3C에서 이미 정리됨. 잔존 시 제거
- `src/Calculator.Core/CalculatorEngine.cs` (40줄, `StandardCalculatorEngine` 대체됨) — 사용처 grep 후 삭제 결정
- `src/ScientificCalculator.App/` 데스크톱 프로젝트 — 본 플랜의 범위 밖. 빌드만 깨지지 않게 유지

### 5.2 테스트 보강
- 속성 기반 테스트(`FsCheck` 또는 수동 데이터셋):
  - `(a+b)−b == a`, `a×b÷b == a` (b≠0), 100 케이스
- 파서 퍼즈 테스트: 무작위 표현식 1000개, 크래시 0
- 단위 변환 왕복 50쌍 (M3A에서 기 추가, 보강)
- `MainViewModelScenarioTests` 12 시나리오 (사용 흐름 전체)

### 5.3 측정 가능한 커버리지 지표
- `Calculator.Core` 라인 커버리지 **≥ 90%**
- `MainViewModel` 명령 커버리지 **≥ 90%**
- Unit/Stats/Graph 서비스 브랜치 커버리지 **≥ 85%**
- 시나리오 테스트 **≥ 12**
- 측정 도구: `dotnet test --collect:"XPlat Code Coverage"` + `reportgenerator`

### 5.4 최종 통합 검증
- 갤럭시 ARM64 실기 30분 시나리오 (계산 → 히스토리·메모 → 단위 → 통계 → 그래프 PNG 공유 → 테마 4종 → 한·영 → 회전 다발)
- `dotnet test` 100+ 통과
- Release AAB + `aapt dump badging` 확인
- 성능·메모리 베이스라인 문서화

### Critical Files
- 데드코드 제거: `SevenSegmentDisplay.cs`, `ExpressionParser.cs`(별도), `CalculatorEngine.cs`
- `tests/Calculator.Core.Tests/PropertyBasedTests.cs` (신규)
- `tests/Calculator.Core.Tests/ExpressionParserFuzzTests.cs` (신규)
- `tests/ScientificCalculator.Mobile.Tests/Scenarios/MainViewModelScenarioTests.cs` (신규)
- `docs/quality/coverage-2026.md` (신규)

### Exit Gate
- 데드코드 0건
- 커버리지 지표 4종 모두 목표 달성
- 30분 시나리오 무크래시
- 이전 모든 마일스톤 Exit Gate 재검증

---

## 마일스톤 요약

| # | 이름 | 핵심 산출물 | 예상 LoC |
|---|---|---|---|
| M0 | spike 정리 | spike 브랜치 보존, 베이스라인 | 0(이동만) |
| M1 | DI Theme/i18n 토대 | ThemeService, 4테마, ~25 i18n키 | ~600 |
| M2A | 서비스 계층 + 테스트 PJ | 8 서비스 인터페이스, 테스트 프로젝트 | ~500 |
| M2B | MainPage MVVM | MainViewModel, VSM 회전, a11y | ~800 |
| M2C | Tool 페이지 MVVM | 4 VM, a11y | ~600 |
| M3A | Unit Converter 전문가화 | 카테고리 12, 단위 90+, 즐겨찾기 | ~500 |
| M3B | Statistics 전문가화 | 13지표 + 회귀 | ~400 |
| M3C | Graph 전문가화 | Parser 정리, 팬/줌/다중/PNG | ~700 |
| M4 | a11y/성능/안정성 | TalkBack 시나리오, 디바운스, 크래시 로그 | ~400 |
| M5 | 데드코드 + 테스트 | 100+ 테스트, 커버리지 90% | ~400 (대부분 테스트) |

각 마일스톤 = 별도 브랜치(`feat/m1-theme-i18n` 등) → PR → 머지.

---

## Verification (전체 통합)

### 빌드·테스트
```powershell
dotnet test ScientificCalculator.sln --collect:"XPlat Code Coverage"
dotnet build src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj -c Release -f net9.0-android
dotnet publish src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj `
  -f net9.0-android -c Release `
  -p:AndroidPackageFormat=apk -p:RuntimeIdentifier=android-arm64 --no-restore
```

### 시각·기능 검증 시나리오(에뮬레이터 + 갤럭시 실기)
1. 언어 전환 → 모든 사용자 노출 텍스트 즉시 반영
2. 테마 4종 순환 → 메인 포함 모든 화면 즉시 변경
3. 메인: `1000+2` → `= 1,002` 미리보기, `+(` 추가 후 유지, 가로/세로 깜빡임 없음
4. 단위: 한국어 단위명, 즐겨찾기 핀
5. 통계: 1변수 13지표, 2변수 회귀 R²
6. 그래프: 핀치, 팬, 다중 함수, PNG 공유
7. TalkBack 시나리오 시트 7개
8. 키 200회 연타 후 UI/메모리 정상

### 정적 검증
- 사용자 노출(XAML Text/Title/Placeholder, DisplayAlert/Prompt 인자) 영어 하드코딩 0건
- `SevenSegmentDisplay`/중복 `ExpressionParser`/구 `CalculatorEngine` 참조 0건
- 코드비하인드 라인 수: MainPage ≤ 30, 그 외 페이지 ≤ 30
- 커버리지 4개 지표 충족

### 출시 차원(범위 외)
Play Store 제출, IAP, 광고, privacy URL 호스팅, Data Safety는 본 플랜 완료 후 별도 작업.

---

## 재사용할 기존 자산

- `src/Calculator.Core/StandardCalculatorEngine.cs` — 인터페이스 래핑만, 본체 유지
- `src/Calculator.Core/HighPrecisionTrig.cs`, `src/Calculator.Core/ExpandedScientificFunctions.cs` — 그대로
- `src/Calculator.Core/HistoryPreviewFormatter.cs` — 그대로
- `src/ScientificCalculator.Mobile/Services/HapticService.cs` — 인터페이스화
- `src/ScientificCalculator.Mobile/App.xaml` Style — 색상 키 추출만, Style 구조 보존
- 기존 28 Core 테스트 — 유지, 신규는 추가

## 신규 의존성

- `CommunityToolkit.Mvvm`
- `NSubstitute` 또는 `Moq` (테스트)
- (선택) `FsCheck` — 속성 기반 테스트. 수동 데이터셋으로 대체 가능
- (선택) `coverlet.collector` + `reportgenerator` — 커버리지

---

## 부록 A — spike에서 가져올 아이디어 목록

M0에서 `spike/premium-calculator` 커밋 `504e284`를 보존하고 확인한 결과, 본 라인에는 코드를 직접 가져오지 않고 아래 아이디어만 재사용한다.

- 설정 페이지 IA: `General`, `Pro launch`, `App` 섹션으로 나누는 구조는 유지 후보. 다만 M1/M2C에서 i18n, a11y, MVVM 기준으로 다시 구현한다.
- Pro 도구 명명: `Graph`, `Units`, `Stats`, `Export history CSV`, `Developer Pro preview`는 사용자에게 의미가 빠르게 전달되어 M2C/M3의 명명 기준으로 사용한다.
- 테마 4종 이름: `Casio Green`, `Pure Dark`, `Solar Light`, `Sepia`를 M1 테마 사전 이름과 설정 UI 표시명 기준으로 사용한다.
- Graph 기본 UX: `sin(x)` 기본 예시, `Start/End/Step`, `RAD/DEG` 토글은 M3C의 초기 그래프 입력 모델 참고안으로 둔다.
- CSV export UX: 히스토리 JSON을 CSV로 변환해 공유하는 흐름은 M2A의 `IHistoryExportService`와 M3 이후 export UX의 참고안으로 둔다.
- 제외: spike의 `AppThemeService`, `PremiumStateService`, `HistoryExportService` static 구현은 A+ 비기능 원칙과 충돌하므로 본 라인에 직접 이식하지 않는다.
