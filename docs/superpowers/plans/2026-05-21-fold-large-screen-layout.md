# Fold Large-Screen Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 폴드/태블릿 가로 펼침 화면에서 계산기 버튼이 전체 폭으로 과도하게 늘어나지 않도록 계산기 영역을 제한하고, 남는 영역을 히스토리/메모 보조 패널로 사용한다.

**Architecture:** 새 스킨이나 별도 앱 화면을 만들지 않고, 기존 `MainPage.xaml` 안에 대화면 전용 2열 shell을 추가한다. `MainViewModel.IsLargeScreen`과 `IsLandscape`를 조합해 phone/narrow 화면은 기존 단일 계산기를 유지하고, large landscape에서만 계산기 + 보조 패널을 보여준다.

**Tech Stack:** .NET MAUI XAML, CommunityToolkit MVVM, xUnit XAML structure tests, project agent loop `scripts/agent-loop/Deploy-AndCapture.ps1`.

---

## 파일 구조

- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
  - `CalculatorShell` 바깥/안쪽 레이아웃에 large landscape 전용 2열 구조를 추가한다.
  - 계산기 본체는 최대 폭을 제한하고, 보조 패널은 `History`와 현재 메모/최근 계산 요약을 보여주는 영역으로 둔다.
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`
  - `OnSizeAllocated`에서 이미 설정하는 `IsLargeScreen` 기준은 유지한다.
  - 필요하면 `UseLargeLandscapeLayout` 계산용 속성을 ViewModel로 옮기는 대신, 우선 XAML DataTrigger 조합으로 해결한다.
- Modify: `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
  - 필요한 경우 `IsLargeLandscape` 읽기 전용 속성을 추가한다.
  - `IsLargeScreen` 또는 `IsLandscape` 변경 시 `IsLargeLandscape` 변경 알림을 같이 보낸다.
- Modify: `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs`
  - large landscape 레이아웃의 최대폭, 2열 구조, 보조 패널 존재, 기존 phone landscape 유지 테스트를 추가한다.
- Optional Modify: `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.resx`
  - 보조 패널 제목이 새로 필요할 때만 추가한다. 가능하면 기존 `Hist`, `Memo` 문구를 재사용한다.

---

## 설계 기준

- 폰/좁은 화면: 현재 단일 계산기 레이아웃을 그대로 유지한다.
- Fold 세로/큰 화면: 계산기 최대 폭을 제한하고 중앙 배치한다. 보조 패널은 띄우지 않는다.
- Fold 가로/펼침: 계산기 영역은 최대 폭 약 `720-840dp` 범위로 제한하고, 남는 영역에 보조 패널을 둔다.
- 보조 패널 1차 버전은 복잡한 새 기능이 아니라 `HIST`, `MEMO`, 최근 계산 목록의 가시성을 높이는 수준으로 시작한다.
- 버튼 크기는 커지더라도 계산기 조작 밀도가 무너지지 않게 하고, Fold 가로에서 버튼이 “확대된 폰 UI”처럼 보이지 않게 한다.

---

## Regression And Tradeoff Risks

| Risk | Impact |
| --- | --- |
| large landscape 조건을 잘못 잡으면 일반 폰 가로모드도 2열 레이아웃으로 바뀔 수 있다. | 기존 폰 사용자 조작 습관이 깨지고 버튼이 작아질 수 있다. |
| 계산기 최대 폭을 제한하면 Fold 가로에서 긴 결과 표시 폭이 기존보다 줄어들 수 있다. | 큰 숫자 표시 개선과 충돌할 수 있다. 결과창이 너무 좁아 보이면 사용자가 퇴보로 느낄 수 있다. |
| 보조 패널을 항상 보이게 하면 `HIST` 오버레이와 역할이 겹칠 수 있다. | 히스토리를 여는 기존 버튼 동작이 혼란스러워질 수 있다. |
| XAML VisualState가 많아지면 기존 SCI/SCI+ 전환, Brushed Aluminum 버튼 간격, `=` 중앙 정렬이 다시 흔들릴 수 있다. | 최근 반복 회귀가 있었던 부분이므로 보호해야 한다. |
| Fold AVD의 CLOSED/HALF_OPENED/OPENED 상태가 실제 viewport 차이를 주지 않았기 때문에 접힘 상태 API에 의존하면 검증이 불안정하다. | 기기별로 다른 동작이 나오고 구현 복잡도만 증가할 수 있다. |
| 보조 패널에 많은 내용을 넣으면 첫 구현 범위가 커진다. | UI 품질 확인과 회귀 테스트가 늦어진다. |

---

## Verification Matrix

| Verification | Covers |
| --- | --- |
| `dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore` | XAML 구조, 기존 SCI/SCI+ 배치, `=` 라벨 중앙 정렬, Brushed Aluminum 대비, coachmark 문자열 회귀 |
| 새 테스트: phone landscape VisualState는 `CalculatorContent` 단일 열과 기존 keypad 구조를 유지한다. | 일반 폰 가로모드가 2열로 바뀌는 위험 |
| 새 테스트: large landscape용 root layout은 `*,Auto` 또는 `Auto,*` 2열이며 계산기 column 최대 폭이 존재한다. | Fold 가로에서 계산기 전체 폭 확대 방지 |
| 새 테스트: large portrait에서는 보조 패널이 숨겨지고 `CalculatorShell.MaximumWidthRequest`가 제한된다. | Fold 세로 중앙 계산기 유지 |
| 새 테스트: assistant panel은 히스토리/메모 영역을 가지되 기존 `HistoryOverlayView`를 즉시 생성하지 않는다. | 기존 `HIST` 버튼, 지연 로딩, 히스토리 오버레이 회귀 |
| 에뮬레이터 캡처: Fold unfolded portrait / unfolded landscape / phone portrait / phone landscape | 실제 화면 비율별 배치 검증 |
| Brushed Aluminum SCI+ Fold landscape 캡처 | 과학 버튼 대비와 버튼 간격 회귀 |
| 긴 결과 입력 수동 확인: `9` 반복, `1E+...` 형태 결과 | 결과창 폭 제한이 긴 숫자 표시를 과도하게 해치지 않는지 확인 |

---

## Task 1: 현재 레이아웃 보호 테스트 추가

**Files:**
- Modify: `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs`

- [ ] **Step 1: 폰 가로모드 보호 테스트를 추가한다**

Add a test near existing landscape tests:

```csharp
[Fact]
public void PhoneLandscapeKeepsSingleCalculatorLayout()
{
    var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

    AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "ColumnDefinitions", "*");
    AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "Grid.Column", "0");
    AssertVisualStateSetter(document, "Landscape", "LandscapeBasicKeypadGrid", "Grid.Column", "0");
    AssertVisualStateSetter(document, "Landscape", "LandscapeScientificKeypadGrid", "Grid.Column", "0");
}
```

- [ ] **Step 2: 테스트를 실행해서 현재 보호 테스트가 통과하는지 확인한다**

Run:

```powershell
dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore
```

Expected: PASS.

- [ ] **Step 3: 커밋하지 않는다**

이 작업은 다음 구현과 함께 하나의 기능 커밋으로 묶는다.

---

## Task 2: large landscape 상태 모델 추가

**Files:**
- Modify: `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- Modify: `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs`

- [ ] **Step 1: `MainViewModel`에 `IsLargeLandscape` 속성을 추가한다**

Implementation shape:

```csharp
public bool IsLargeLandscape => IsLargeScreen && IsLandscape;
```

`SetIsLandscape`와 `SetIsLargeScreen`에서 값이 바뀌면 `OnPropertyChanged(nameof(IsLargeLandscape));`를 함께 호출한다.

- [ ] **Step 2: 속성 변경 테스트가 이미 있으면 추가하고, 없으면 XAML 테스트로 사용처를 검증한다**

Add XAML usage assertion after Task 3 creates the state:

```csharp
AssertVisualStateContainsStateTrigger(document, "LargeLandscape", "{Binding IsLargeLandscape}");
```

If no helper exists, add:

```csharp
private static void AssertVisualStateContainsStateTrigger(XDocument document, string stateName, string binding)
{
    var state = document.Descendants()
        .Single(element =>
            element.Name.LocalName == "VisualState" &&
            GetOptionalAttribute(element, "Name") == stateName);

    Assert.Contains(state.Descendants(), element =>
        element.Name.LocalName == "StateTrigger" &&
        GetOptionalAttribute(element, "IsActive") == binding);
}
```

- [ ] **Step 3: 테스트를 실행한다**

Run:

```powershell
dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore
```

Expected after implementation: PASS.

---

## Task 3: large landscape 2열 shell 추가

**Files:**
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Modify: `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs`

- [ ] **Step 1: `CalculatorShell` 주변에 large-screen host를 명확히 만든다**

Target shape:

```xml
<Grid x:Name="LargeScreenHost"
      ColumnSpacing="16"
      HorizontalOptions="Center"
      VerticalOptions="Center">
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>

    <Border x:Name="CalculatorShell"
            Grid.Column="0"
            MaximumWidthRequest="720">
        ...
    </Border>

    <Border x:Name="LargeScreenSidePanel"
            Grid.Column="1"
            IsVisible="False"
            MaximumWidthRequest="420">
        ...
    </Border>
</Grid>
```

Use actual existing `CalculatorShell` content; do not duplicate calculator controls.

- [ ] **Step 2: VisualState `LargeLandscape`를 추가한다**

Target state:

```xml
<VisualState x:Name="LargeLandscape">
    <VisualState.StateTriggers>
        <StateTrigger IsActive="{Binding IsLargeLandscape}" />
    </VisualState.StateTriggers>
    <VisualState.Setters>
        <Setter TargetName="LargeScreenHost" Property="ColumnDefinitions" Value="Auto,360" />
        <Setter TargetName="LargeScreenHost" Property="ColumnSpacing" Value="16" />
        <Setter TargetName="CalculatorShell" Property="MaximumWidthRequest" Value="760" />
        <Setter TargetName="LargeScreenSidePanel" Property="IsVisible" Value="True" />
    </VisualState.Setters>
</VisualState>
```

Exact values can be tuned after screenshots, but the first pass should avoid full-width button stretching.

- [ ] **Step 3: XAML 구조 테스트를 추가한다**

Add:

```csharp
[Fact]
public void LargeLandscapeUsesBoundedCalculatorWithSidePanel()
{
    var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

    var host = FindNamedElement(document, "LargeScreenHost");
    var shell = FindNamedElement(document, "CalculatorShell");
    var sidePanel = FindNamedElement(document, "LargeScreenSidePanel");

    Assert.Equal("Grid", host.Name.LocalName);
    Assert.Equal("Border", shell.Name.LocalName);
    Assert.Equal("Border", sidePanel.Name.LocalName);
    AssertVisualStateContainsStateTrigger(document, "LargeLandscape", "{Binding IsLargeLandscape}");
    AssertVisualStateSetter(document, "LargeLandscape", "LargeScreenSidePanel", "IsVisible", "True");
    AssertVisualStateSetter(document, "LargeLandscape", "CalculatorShell", "MaximumWidthRequest", "760");
}
```

- [ ] **Step 4: 테스트를 실행한다**

Run:

```powershell
dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore
```

Expected: PASS.

---

## Task 4: 보조 패널 1차 구성

**Files:**
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Optional Modify: `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.resx`
- Optional Modify: `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.ko.resx`
- Modify: `tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs`

- [ ] **Step 1: 보조 패널에는 새 복잡 기능 대신 기존 데이터를 배치한다**

Panel content target:

```xml
<VerticalStackLayout Spacing="12" Padding="14">
    <Label AutomationId="LargePanel_HistoryTitle"
           Text="HIST"
           FontFamily="{StaticResource KeyLabelFont}"
           FontAttributes="Bold" />
    <CollectionView AutomationId="LargePanel_RecentHistory"
                    ItemsSource="{Binding HistoryEntries}"
                    SelectionMode="None"
                    MaximumHeightRequest="320">
        ...
    </CollectionView>
    <Label AutomationId="LargePanel_MemoTitle"
           Text="MEMO"
           FontFamily="{StaticResource KeyLabelFont}"
           FontAttributes="Bold" />
    <Label AutomationId="LargePanel_CurrentMemo"
           Text="{Binding CurrentMemo}"
           MaxLines="4" />
</VerticalStackLayout>
```

Use existing ViewModel property names. If `HistoryEntries` or `CurrentMemo` names differ, use the exact existing properties from `MainViewModel`.

- [ ] **Step 2: 기존 `HIST` 오버레이 동작은 유지한다**

Do not remove:

```csharp
EnsureHistoryOverlay();
```

Do not place `HistoryOverlayView` directly inside `MainPage.xaml`; it must remain deferred.

- [ ] **Step 3: 보조 패널 테스트를 추가한다**

Add:

```csharp
[Fact]
public void LargeScreenSidePanelShowsHistoryAndMemoWithoutEagerOverlay()
{
    var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

    Assert.NotNull(FindByAutomationId(document, "LargePanel_HistoryTitle"));
    Assert.NotNull(FindByAutomationId(document, "LargePanel_RecentHistory"));
    Assert.NotNull(FindByAutomationId(document, "LargePanel_MemoTitle"));
    Assert.NotNull(FindByAutomationId(document, "LargePanel_CurrentMemo"));
    Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "Name") == "HistoryOverlay");
}
```

- [ ] **Step 4: 테스트를 실행한다**

Run:

```powershell
dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore
```

Expected: PASS.

---

## Task 5: 에뮬레이터 실기 검증

**Files:**
- No source file changes unless screenshot review finds layout issues.
- Evidence output: `docs/quality/ui-evidence/2026-05-21/` or current date folder.

- [ ] **Step 1: Fold 에뮬레이터에 설치/실행한다**

Run only the project agent loop:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment
```

If x86_64 Debug runtime issue recurs on Fold AVD, use the SSOT fallback path documented in `docs/agents/emulator-loop.md`; do not call raw `adb install`.

- [ ] **Step 2: Fold unfolded portrait/landscape 캡처를 만든다**

Run:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator
```

Capture the visible state after manually rotating/folding as needed. Avoid repeated `capture -Both` during normal UI inspection because it changes rotation.

- [ ] **Step 3: 일반 폰 에뮬레이터 또는 갤럭시에서 phone portrait/landscape를 확인한다**

Run:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment
```

Then capture portrait and landscape. Confirm phone landscape still looks like the current calculator, not a 2-column Fold layout.

- [ ] **Step 4: 수동 QA 체크**

Check:

- Fold landscape: calculator width is bounded; side panel is visible; buttons no longer stretch across the whole display.
- Fold portrait: calculator is centered or bounded; no side panel.
- Phone portrait/landscape: current UI preserved.
- SCI+ Brushed Aluminum: `sin/cos/tan/log/ln` contrast remains readable.
- `=` button: no new misalignment introduced.
- Long result: display still uses available calculator display width sensibly.

---

## Task 6: 최종 검증과 커밋

**Files:**
- Commit only source/tests/docs created for this feature.

- [ ] **Step 1: 전체 관련 테스트 실행**

Run:

```powershell
dotnet test tests/ScientificCalculator.Mobile.Tests/ScientificCalculator.Mobile.Tests.csproj --no-restore
```

Expected: PASS.

- [ ] **Step 2: 상태 확인**

Run:

```powershell
git status --short
git diff --stat
```

Expected: only intentional source/test/evidence files are changed.

- [ ] **Step 3: 커밋**

Commit message:

```bash
git add src/ScientificCalculator.Mobile/MainPage.xaml src/ScientificCalculator.Mobile/MainPage.xaml.cs src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs tests/ScientificCalculator.Mobile.Tests/Views/MainPageXamlTests.cs docs/superpowers/plans/2026-05-21-fold-large-screen-layout.md
git commit -m "feat(mobile): add fold large-screen calculator layout"
```

If screenshot evidence files are intentionally versioned in this repo, include only the final representative captures, not every experimental screenshot.

---

## Self-Review

- Spec coverage: 폴드 별도 스킨 불필요, 한쪽 계산기 + 보조 패널, 폰/좁은 화면 유지, Fold 상태보다 화면 폭 기준 adaptive layout 적용을 모두 포함한다.
- Placeholder scan: 각 작업은 파일, 테스트, 명령, 기대 결과를 포함한다.
- Type consistency: `IsLargeLandscape`, `LargeScreenHost`, `LargeScreenSidePanel`, `CalculatorShell` 이름을 전 작업에서 동일하게 사용한다.
