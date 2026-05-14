---
title: Retro Scientific Calculator — UI/UX A+ 플랜
type: ui-plan
status: active
date: 2026-05-14
target-runner: codex
---

# Retro Scientific Calculator — UI/UX A+ 플랜

## 이 문서를 사용하는 방법

- 이 플랜은 **8단계 마일스톤(MU0 → MU7)** 으로 구성된다. **위에서부터 순서대로** 진행한다.
- 한 번에 한 마일스톤만 작업한다. 마일스톤 시작 시 그 마일스톤의 `Goal`, `작업`, `Critical Files`, `Exit Gate`만 컨텍스트에 올린다.
- 각 마일스톤 = 별도 브랜치 + PR. 브랜치명 규칙: `feat/ui{번호}-{slug}` (예: `feat/ui1-lcd-display`).
- 공통 종료 조건(매번 반복):
  1. `dotnet test ScientificCalculator.sln` 통과 — UI 변경이 ViewModel 테스트를 깨면 안 됨
  2. Android Release 빌드 통과
  3. 갤럭시 ARM64 signed APK 퍼블리시
  4. 변경된 화면을 **4테마 × 가로/세로** 모두 캡처해서 `docs/quality/ui-evidence/MU{n}/` 에 저장
- 비기능 원칙은 항상 적용된다(아래).
- A+ 품질 플랜(`2026-05-14-aplus-quality-plan.md`)의 산출물(테마 4종, i18n, MVVM, a11y)을 **부수지 않는다**. UI 마감만 한다.

---

## Context

현재(2026-05-14 빌드) 평가:

- 기능·테스트·아키텍처: A− 이상
- **UI/UX 실측 등급: B / B+**

실제 에뮬레이터 캡처(`ui_now_landscape.png`, 2026-05-14)로 확정한 약점 인벤토리:

1. ~~가로 모드 미구현~~ — **닫혀 있음** (LCD 좌/키패드 우, 함수 키 행 펼침 확인)
2. **LCD 7-세그 폰트 회귀** — 결과 자리가 sans-serif. 이전 빌드에 있던 DSEG 폰트 회귀
3. **`=` 키 크기 시그니처 없음** — 모든 키 동일 크기, 카시오의 큰 `=` 부재
4. **LCD 상태 인디케이터 띠 부재** — DEG/M/햅틱 상태가 LCD 안에 없음(툴바에만)
5. **풀 히스토리 진입점이 툴바 `기록` 한 곳뿐** — LCD 우상단 펼침 아이콘 없음
6. **에러 표현 무덤덤** — `calc_power_overflow_error.png` 가 일반 텍스트
7. **풀 히스토리 시트 시각 계층 약함** — 백드롭 dim 약함
8. **첫 진입 빈 LCD** — 발견 가능성 0
9. **앱 아이콘/스플래시 단색 SVG**
10. ~~준비된 자산 미사용~~ — **닫혀 있음** (CasioNumberKey/OperatorKey 그라데이션 실 적용 확인)

이 플랜은 위 9개를 모두 닫고, **A+ UI/UX**(= 카시오 룩이 실제로 카시오처럼 보이고, 가로·세로 모두 유려하며, 모션·피드백·온보딩까지 갖춘 상태)에 도달한다.

---

## 비기능 원칙 (전 마일스톤 공통)

- 신규 색/크기/간격은 **모두 ResourceDictionary 키**로. 인라인 hex 금지.
- 모션은 모두 ≤ 200ms, 동시에 한 곳만 움직인다.
- `AutomationId` + `SemanticProperties` 보존 — UI 리뉴얼 중 a11y 회귀 0.
- 4테마(Casio Green / Pure Dark / Solar Light / Sepia) 모두 동등하게 적용. 한 테마 전용 분기 금지.
- 코드비하인드 ≤ 30줄 유지. 모션·애니메이션은 **Behavior** 로.
- 사용자 노출 텍스트는 `AppResources.{resx,ko.resx}` 키 경유.
- 캡처 evidence 없는 마일스톤은 머지 불가.

---

## Milestone MU0 — 디자인 토큰 정리 + 회귀 진단

**Goal:** 다음 7개 마일스톤이 올라탈 토큰 시스템과 회귀 원인 파악.

### 작업
1. **LCD 폰트 회귀 원인 파악**
   - `git log -p -- src/ScientificCalculator.Mobile/MainPage.xaml` 으로 결과 디스플레이 `FontFamily` 가 언제 바뀌었는지 추적
   - `calc_history_use_final.png` 와 동일한 7-세그 룩이 어떤 커밋에서 적용/해제됐는지 기록
2. **준비된 자산 사용 매트릭스 작성**
   - `CasioGreen.xaml` 에 정의된 25+ 리소스 키 각각이 XAML 어디에서 실제로 참조되는지 grep — `Resources/Themes/*.xaml` 정의와 `MainPage.xaml`/`Pages/*.xaml` 사용을 비교한 매트릭스를 `docs/quality/ui-token-usage.md`에 표로
3. **디자인 토큰 보강**
   - `Resources/Styles/Dimensions.xaml` 신규 — `KeyHeight`, `KeyHeightTall`(= 키용 2배), `KeyCornerRadius`, `KeyBevelHighlight`, `KeyBevelShadow`, `LcdGlowRadius`, `DisplayInnerPadding`, `MiniHistoryLineHeight`, `GapXS=4 / S=8 / M=12 / L=16 / XL=24`(8pt 그리드)
   - `Resources/Styles/Typography.xaml` 신규 — `LcdResultFont`, `LcdExpressionFont`, `LcdMiniHistoryFont`, `KeyLabelFont`, `ToolbarLabelFont` (FontFamily + Size + Tracking)
   - `Resources/Fonts/` 에 `DSEG7Classic-Bold.ttf` (또는 `Share Tech Mono`) 추가 후 `MauiProgram.cs` 등록
4. **베이스라인 캡처**
   - 현재 빌드의 4테마 × 가로/세로 × (메인, 히스토리 펼침, 단위, 통계, 그래프) = 40장 스크린샷을 `docs/quality/ui-evidence/MU0-baseline/` 에 저장

### Critical Files
- `src/ScientificCalculator.Mobile/Resources/Styles/Dimensions.xaml` (신규)
- `src/ScientificCalculator.Mobile/Resources/Styles/Typography.xaml` (신규)
- `src/ScientificCalculator.Mobile/Resources/Fonts/DSEG7Classic-Bold.ttf` (신규)
- `src/ScientificCalculator.Mobile/MauiProgram.cs` (폰트 등록)
- `src/ScientificCalculator.Mobile/App.xaml` (Dimensions/Typography 머지)
- `docs/quality/ui-token-usage.md` (신규, 사용 매트릭스)
- `docs/quality/ui-evidence/MU0-baseline/` (40장)

### Exit Gate
- LCD 폰트 회귀가 언제·왜 발생했는지 1줄 결론 기록
- 정의되어 있으나 사용되지 않는 카시오 리소스 키 목록 확보
- 8pt 그리드 토큰과 타이포 스타일이 App.xaml에서 머지되어 빌드 통과
- 베이스라인 40장 캡처 완료

---

## Milestone MU1 — LCD 디스플레이 마감

**Goal:** 결과 디스플레이가 진짜 카시오 LCD처럼 보이게 한다. UI/UX 인상의 50%가 여기서 결정된다.

### 1.1 7-세그 폰트 복귀
- 결과 텍스트(`= 1,234`)만 `LcdResultFont` 적용. 표현식·미리보기·미니 히스토리는 일반 모노 폰트(`LcdExpressionFont`, `LcdMiniHistoryFont`)
- 한글·기호 미지원 글리프는 시스템 폰트로 자동 폴백(`FontAutoScalingEnabled="True"` 유지)

### 1.2 LCD 베젤 & 글로우
- LCD 박스: outer shadow 0/2/8 (`CasioDisplayShadow`), inner highlight 1px (`#FFFFFF` 12%)
- 결과 텍스트 뒤에 0–8px outer glow (테마 `DisplayText` 색의 30%) — `Shadow` 속성 사용
- LCD 배경에 미세한 노이즈/스캔라인은 **하지 말 것**(스큐어모피즘 과잉)

### 1.3 결과/식/미니 히스토리 계층
- 결과 폰트 크기 : 식 : 미리보기 : 미니히스토리 = **1.0 : 0.62 : 0.55 : 0.42**
- 미니 히스토리: 5줄 → **3줄**, 줄간격 1.4em, 컬러 `DisplayMutedText`
- 우상단의 작은 "기록" 아이콘을 24dp로 키우고 `AutomationId="Lcd_OpenHistory"`

### 1.4 상태 인디케이터 띠
- LCD 상단 좌측에 `DEG`/`RAD`, `M`, 햅틱 ON 표시를 8pt 라벨로 묶음
- `M` 인디케이터는 메모리 채워질 때 한 번 글로우 (`Behaviors/IndicatorGlowBehavior.cs`)

### a11y (MU1 분담)
- 결과 디스플레이 `SemanticProperties.Description` 을 "결과: {표현식} 은 {결과}" 형태 합성

### Critical Files
- `src/ScientificCalculator.Mobile/MainPage.xaml` (디스플레이 영역)
- `src/ScientificCalculator.Mobile/Views/Behaviors/IndicatorGlowBehavior.cs` (신규)
- `src/ScientificCalculator.Mobile/Resources/Styles/Typography.xaml`

### Exit Gate
- 결과 자리에 7-세그 폰트가 보임 (캡처 4테마)
- LCD 글로우가 라이트/다크 테마 모두에서 자연스러움
- 미니 히스토리 3줄, 줄간격 측정값 1.4em 일치
- `dotnet test` 통과 (DisplayFormatter 회귀 없음)
- evidence 8장 (4테마 × 포트레이트, 풀 LCD)

---

## Milestone MU2 — 키패드 리뉴얼

**Goal:** 카시오 시그니처를 실제로 보이게 한다. `calc_casio_final_preview.png` 의 디자인 의도가 실빌드에 안 들어가 있는 상태를 종료.

### 2.1 키 모양 & 베벨
- 모서리: `KeyCornerRadius = 12` (현재 4–6 추정)
- 상단 1px highlight `#FFFFFF` @ 12%, 하단 2px shadow `CasioKeyShadowBrush`
- 누름 상태: `VisualStateManager` `Pressed` 에서 highlight 제거 + 1px 아래로 + 색 −8% brightness

### 2.2 색 대비 강화 (카시오 시그니처)
- 숫자키(0–9, `.`): `CasioNumberKeyBrush` (이미 정의됨, 사용 안 됨) 그대로 적용
- 연산자키(+, −, ×, ÷): `CasioOperatorKeyBrush` 적용 + 텍스트 `ButtonTextLight`
- 액센트(AC): `CasioAccentKeyBrush`
- 이퀄(`=`): `CasioEqualKeyBrush`
- 4테마 각각의 키 brush가 정의되어 있는지 확인. 없으면 추가 (Dark/Solar/Sepia)

### 2.3 `=` 키 시그니처 — 세로 2칸
- `MainPage.xaml` Grid에서 `=` 키를 **2행 span**
- 옆 0 키와 `.` 키 배치 재정렬
- 가로 모드에선 가로 2칸(MU3에서 결정)

### 2.4 상단 툴바
- **현재 한국어 라벨 `SCI / DEG / 기록 / 메모 / 설정` 이미 적용** — 회귀만 검증
- 영문 시 `Sci / Deg / Hist / Memo / Settings` 라벨 확인
- 색은 `CasioToolbarKeyBrush` 유지하되 텍스트 트래킹 0.5px 미세 조정만

### 2.5 키 라벨 폰트
- 숫자: `KeyLabelFont` 24pt 강조
- 연산자(`+ − × ÷`): 28pt — 약간 더 크게 (스캔성)
- 영문 키(AC, %, APPLY): 14pt 상단 정렬

### a11y (MU2 분담)
- 30개 키 `AutomationId` 보존 검증, 색 대비 4.5:1 이상 확인 (특히 Solar Light 테마)

### Critical Files
- `src/ScientificCalculator.Mobile/MainPage.xaml` (키 영역 전면)
- `src/ScientificCalculator.Mobile/Resources/Themes/*.xaml` (4테마 키 brush 정합)
- `src/ScientificCalculator.Mobile/Resources/Styles/Buttons.xaml` (신규, `CasioKeyBaseStyle` + `Pressed` VSM)

### Exit Gate
- 숫자/연산자/액션/이퀄 4 카테고리 색 대비가 4테마 모두에서 시각적으로 또렷
- `=` 키가 세로 2칸으로 보임 (포트레이트)
- 누름 시 시각 피드백 확인 (영상 또는 연속 캡처)
- 색 대비 4.5:1 검증 표가 `docs/quality/ui-evidence/MU2/contrast.md` 에 기록
- evidence 16장 (4테마 × 메인 + 누름 상태)

---

## Milestone MU3 — 가로 모드 미세 조정 (축소)

**Goal:** 이미 잘 구현된 가로 레이아웃의 마지막 결을 마감한다.

**상태:** 2026-05-14 에뮬레이터 실측(`ui_now_landscape.png`)으로 확인 — LCD 좌 50% / 키패드 우 50%, 함수 키 첫째 행(`(), x^y, √, π`) 자동 노출, 한국어 툴바(`기록/메모/설정`) 적용까지 완료. **원안의 6h → 2h** 로 축소.

### 3.1 가로 = 키 세로 2칸
- 현재 가로에서 `=` 키가 마지막 행 1칸 — 카시오 시그니처를 위해 **마지막 2행 세로 2칸** 으로 확장
- 옆 `0` / `.` 키 위치 정리

### 3.2 가로 미니 히스토리 라인 수
- 현재 3줄로 적절. 줄 간격 1.4em 검증 후 필요 시 미세 조정만

### 3.3 LCD 내부 상태 인디케이터 띠
- 가로에선 LCD 폭이 넉넉 — LCD 우상단에 `DEG` / `M` / 햅틱 인디케이터를 1줄 8pt 라벨로 배치 (포트레이트도 같이 적용 — MU1 1.4 항목과 동기)

### 3.4 회귀 검증
- 회전 10회 깜빡임 0 (기존 VSM 동작)
- 가로 TalkBack 순회 좌상 → 우하 정상

### Critical Files
- `src/ScientificCalculator.Mobile/MainPage.xaml` (가로 VSM 의 `=` Span 보강, 인디케이터 띠)

### Exit Gate
- 가로 `=` 키가 세로 2칸으로 보임
- LCD 상태 인디케이터가 4테마 모두에서 가독
- evidence 4장 (4테마 × 가로)

---

## Milestone MU4 — 에러 & 피드백 강화

**Goal:** 사용자가 무언가 잘못했을 때 앱이 "살아있는" 인상을 주게 한다.

### 4.1 에러 시각화
- 결과 텍스트가 에러 상태일 때 컬러 `DangerText` (`CasioGreen.xaml`에 이미 정의 `#A33D25`)
- 식 아래 한국어 메시지: `Errors_DivideByZero`("0으로 나눌 수 없습니다") 같은 i18n 키 — M4에서 정의됨, MU4는 노출만
- 결과 디스플레이 좌우 6px 쉐이크 100ms (한 번)

### 4.2 햅틱
- 키 누름: light tick (기존 유지)
- 에러: heavy thud
- = 입력 성공: medium tick

### 4.3 빈 상태 카피
- 첫 실행: LCD 미니 히스토리 영역에 회색 placeholder `"예: sin(30)"` `"예: 1024 × 768"` 2줄
- 첫 키 입력과 함께 사라짐 — 이후 영구 사라짐 (`Preferences("HasUsedApp", true)`)
- 히스토리/통계/그래프 빈 화면에 각각 1줄 빈 상태 카피 + "예시 넣어보기" 칩

### Critical Files
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs` (에러 색 상태)
- `src/ScientificCalculator.Mobile/Views/Behaviors/ShakeBehavior.cs` (신규)
- `src/ScientificCalculator.Mobile/Services/IHapticService.cs` (구분 메서드 추가)
- `src/ScientificCalculator.Mobile/Pages/*.xaml` (빈 상태 카피)
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.{resx,ko.resx}` (`Empty_*` 키 5개, `Errors_*` 노출)

### Exit Gate
- `1/0` 입력 시: 빨강 + 쉐이크 + 햅틱 + 한글 메시지 4종 동시 확인
- 첫 실행 placeholder 동작, 두 번째 실행 비노출
- 빈 상태 카피가 4페이지 모두에 존재
- evidence 6장 (에러, 첫 실행, 빈 통계/그래프/단위)

---

## Milestone MU5 — 모션 & 마이크로 인터랙션

**Goal:** A+의 결을 만든다. **과잉 금지** — 6개 이내.

### 5.1 모션 6종 (전부 ≤ 200ms)
1. **키 누름**: 1px 아래 + 색 −8%, 60ms in / 80ms out
2. **결과 등장**(`=` 직후): 결과 숫자가 위에서 8px 슬라이드 인, 120ms ease-out
3. **히스토리 추가**: 새 항목이 LCD에서 미니히스토리로 떨어지는 200ms fade+slide
4. **에러 쉐이크**: MU4의 100ms 쉐이크
5. **테마 전환**: 색상 cross-fade 200ms (현재 즉시 → 부드럽게)
6. **시트 등장**: 풀 히스토리 시트 spring (220ms damped)

### 5.2 백드롭
- 풀 히스토리 시트 등장 시 백드롭 dim `CasioHistoryScrim`(이미 정의 `#55000000`) 적용 검증 — 현재 약함
- 시트 드래그 핸들(상단 36×4dp 막대) 추가

### 5.3 모션 비활성화 옵션 (a11y)
- 설정 페이지에 "모션 줄이기" 스위치
- 시스템 `Reduce Motion` 감지 시 자동 적용

### Critical Files
- `src/ScientificCalculator.Mobile/Views/Behaviors/{KeyPress,ResultEntry,HistoryDrop,Shake,ThemeFade,SheetSpring}Behavior.cs`
- `src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml` (모션 줄이기 스위치)
- `src/ScientificCalculator.Mobile/ViewModels/SettingsViewModel.cs`

### Exit Gate
- 6 모션 모두 동영상으로 캡처 (`docs/quality/ui-evidence/MU5/motion.mp4` 30s 이내)
- 모션 줄이기 ON 시 모든 모션 0
- 시트 dim 시각적으로 명확
- `dotnet test` 통과

---

## Milestone MU6 — 히스토리/온보딩 마감

**Goal:** 첫 사용자가 "이 앱이 뭘 하는지" 30초 안에 이해하게.

### 6.1 풀 히스토리 시트 가독성
- 카드 행 패딩 12dp → 16dp
- 식(좌), 결과(우) 비율 60:40
- 결과 텍스트가 식보다 1.1배 큼, 셈컴 폰트
- 각 행 우측에 메모 ✎ / 삭제 ✕ 아이콘 노출 (현재 long-press만일 가능성)
- 빈 상태: "계산을 시작하면 여기 기록됩니다" + 예시 칩 3개

### 6.2 첫 실행 코치마크
- 1회성, `Preferences("CoachShown", false)` 기준
- 3장: ① 미리보기 영역 ② HIST/MEMO 툴바 ③ SCI 토글
- 각 1초 자동 진행 + 스킵 버튼 우상단
- 다국어 (한·영)

### 6.3 단위/통계/그래프 페이지 빈 상태
- 단위 변환: 즐겨찾기 핀 칩이 비어 있을 때 "자주 쓰는 단위를 핀 해 두세요"
- 통계: "값을 공백/콤마/줄바꿈으로 구분해서 붙여넣으세요"
- 그래프: 기본 `sin(x)` 비어 있으면 예시 프리셋 칩 3개 (`sin(x)`, `x^2`, `e^x`)

### Critical Files
- `src/ScientificCalculator.Mobile/Pages/HistorySheet.xaml(.cs)` (또는 MainPage 내 시트)
- `src/ScientificCalculator.Mobile/Views/Coachmark/CoachmarkOverlay.xaml(.cs)` (신규)
- `src/ScientificCalculator.Mobile/Pages/{Statistics,Graph,UnitConverter}Page.xaml` (빈 상태)
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.{resx,ko.resx}` (코치/빈 상태 키 ~10개)

### Exit Gate
- 첫 실행 → 코치마크 3장 → 다음 실행에선 비노출
- 4 페이지 빈 상태가 모두 인덱스 + 칩 형태
- 시트 메모/삭제 아이콘 노출, TalkBack 안내 정상
- evidence 8장

---

## Milestone MU7 — 브랜드 + 최종 검증

**Goal:** 앱 아이콘·스플래시까지 닫고, A+ 인증을 위한 evidence 매트릭스를 완성한다.

### 7.1 앱 아이콘
- `Resources/AppIcon/appicon.svg`, `appiconfg.svg` 풀컬러 리디자인
- 모노그램(예: `RC` 또는 `≡`)을 Casio Green 베이스 컬러에 LCD 픽셀 텍스처
- Adaptive Icon: 전경(모노그램) + 배경(테마 베이스 컬러) 분리
- 원형/스퀘어/사각 모두 안전한 마진(108×108dp 권장 영역의 중앙 66dp)

### 7.2 스플래시
- `Resources/Splash/splash.svg` 갱신 — 단색 → "LCD 켜짐" 정적 모티프
- 모션은 MAUI 스플래시 제약상 정적으로

### 7.3 런처 라벨
- 이미 `@string/app_name` 로컬라이즈 됨 — 회귀 검증만

### 7.4 4테마 × 9화면 캡처 매트릭스
- 화면: 메인 포트레이트, 메인 가로, 풀 히스토리, 메모 편집, 설정, 단위, 통계, 그래프, 빈 상태
- 총 **36장** → `docs/quality/ui-evidence/MU7-final/`
- 동일 시점·동일 좌표 보장 위해 `adb shell input` 매크로로 캡처

### 7.5 A+ 체크리스트 검증
다음 항목 모두 ✅ 시에만 머지:
- [ ] 7-세그 폰트가 결과 자리에 적용
- [ ] 키 베벨/누름 모션 4테마 일관
- [ ] 가로 레이아웃이 포트레이트와 구분됨
- [ ] 에러 시 빨강 + 쉐이크 + 햅틱 + 한글
- [ ] 6개 모션 ≤ 200ms, 모션 줄이기 동작
- [ ] 풀 히스토리 시트 dim·시그너처
- [ ] 첫 실행 코치마크 1회
- [ ] 빈 상태 카피 4페이지
- [ ] 앱 아이콘/스플래시 풀컬러
- [ ] 한·영 런처 라벨 회귀 없음
- [ ] 색 대비 4.5:1 (4테마 × 핵심 텍스트 5종)
- [ ] TalkBack 7 시나리오 (M4 시트) 무회귀
- [ ] 시스템 폰트 200%/150% 깨짐 0
- [ ] `dotnet test` 통과
- [ ] 갤럭시 ARM64 APK 퍼블리시·설치 OK

### Critical Files
- `src/ScientificCalculator.Mobile/Resources/AppIcon/appicon.svg`, `appiconfg.svg`
- `src/ScientificCalculator.Mobile/Resources/Splash/splash.svg`
- `docs/quality/ui-evidence/MU7-final/` (36장 + checklist.md)

### Exit Gate
- 36 캡처 매트릭스 완성
- 15장 체크리스트 모두 ✅
- 모든 이전 마일스톤 Exit Gate 재검증

---

## 마일스톤 요약

| # | 이름 | 핵심 산출물 | 예상 시간 |
|---|---|---|---:|
| MU0 | 토큰 + 회귀 진단 | Dimensions/Typography 토큰, DSEG7 폰트, baseline 40장 | 4h |
| MU1 | LCD 디스플레이 | 7-세그 폰트, 글로우, 미니히스토리 3줄, 상태 인디케이터 | 5h |
| MU2 | 키패드 리뉴얼 | 베벨, 색 대비, `=` 2칸, 툴바 i18n | 6h |
| MU3 | 가로 모드 미세 조정 | `=` 세로 2칸, LCD 인디케이터 띠, 회귀 검증 | 2h |
| MU4 | 에러 + 빈 상태 | 빨강·쉐이크·햅틱, 4페이지 빈 상태 | 3h |
| MU5 | 모션 6종 | Behavior 6개, 모션 줄이기 스위치 | 4h |
| MU6 | 히스토리 + 코치마크 | 시트 가독성, 코치마크 3장, 예시 칩 | 5h |
| MU7 | 브랜드 + 최종 검증 | 아이콘/스플래시 풀컬러, 36 캡처, A+ 체크리스트 | 5h |
| **합계** |  |  | **~34h** |

각 마일스톤 = 별도 브랜치(`feat/ui1-lcd-display` …) → PR → 머지.

---

## 비용 대비 효과 메모

가장 큰 점프는 **MU0+MU1+MU2** (LCD 폰트 복귀, 키 베벨/색, = 2칸 시그니처). 여기까지만 끝나도 체감 **B → A−**. 이후 MU3(가로)와 MU7(브랜드)이 **A− → A+** 의 두 축. MU4·MU5·MU6은 "결"을 만드는 마감재로, 빠지면 A에 머문다.

A+의 정의: 첫 화면 1초 안에 "이 앱은 잘 만들었다"는 인상이 오고, 30분 사용 후에도 그 인상이 무너지지 않는 상태.

---

## 범위 밖

- 새 계산 기능 추가 (이미 A 수준)
- 새 Pro 도구 추가
- 광고/IAP 통합
- Play Console 제출, 키스토어 교체, 프라이버시 URL 호스팅 — 출시 정합성 플랜에서 별도 처리

---

## 재사용할 기존 자산

- `Resources/Themes/CasioGreen.xaml` 의 25+ Brush/Color — **이미 정의됨, 안 쓰이는 것이 다수**. MU0의 사용 매트릭스로 활성화
- `CasioKeyAnimationBehavior` (`Views/Behaviors/`) — MU2/MU5에서 확장
- `ThemeService`, `ILocalizationService`, MVVM 인프라 — 그대로
- 기존 421 테스트 — 회귀 검증 그물로 활용

## 신규 의존성

- 폰트: `DSEG7Classic-Bold.ttf` (SIL OFL 라이선스, 무료) 또는 `Share Tech Mono`
- 추가 NuGet 없음 (`CommunityToolkit.Mvvm` 이미 보유, `Microsoft.Maui.Graphics.Skia` 도 그래프에서 보유)
