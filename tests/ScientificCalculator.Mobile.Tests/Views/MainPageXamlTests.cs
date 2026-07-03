using System.Globalization;
using System.Xml.Linq;

namespace ScientificCalculator.Mobile.Tests.Views;

public sealed class MainPageXamlTests
{
    [Fact]
    public void CalculatorShellUsesTightOuterMarginsForLayoutQa()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        var rootGrid = document.Descendants()
            .First(element => element.Name.LocalName == "Grid"
                && GetOptionalAttribute(element, "Padding") is not null);
        var shell = FindNamedElement(document, "CalculatorShell");
        var innerShell = shell.Elements()
            .First(element => element.Name.LocalName == "Border");

        // 외곽(앱 ↔ 화면 가장자리) 여백 제거: 계산기 셸이 화면 좌/우 끝과 시스템 바 경계까지 꽉 차도록
        // 루트 Grid padding을 0으로 둔다. 셸/내곽/LCD 베젤 padding(아래)은 내부 frame band라 유지한다.
        Assert.Equal("0", GetAttribute(rootGrid, "Padding"));
        Assert.Equal("8", GetAttribute(shell, "Padding"));
        Assert.Equal("6", GetAttribute(innerShell, "Padding"));
    }

    [Fact]
    public void CalculatorCanvasSurfaceIsNotMounted()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        var calculatorContent = FindNamedElement(document, "CalculatorContent");

        // Canvas/Skia conversion is retired. The protected calculator body remains
        // native XAML, with no SKCanvasView overlay mounted in the visual tree.
        Assert.Null(GetOptionalAttribute(calculatorContent, "InputTransparent"));
        Assert.DoesNotContain(document.Descendants(), element =>
            element.Name.LocalName.Contains("Canvas", StringComparison.OrdinalIgnoreCase)
            && string.Equals(GetOptionalAttribute(element, "AutomationId"), "Calculator_Canvas", StringComparison.Ordinal));
    }

    [Fact]
    public void FirstPortraitFrameUsesBoundLayoutRowsInsteadOfStaleHardCodedHeights()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        Assert.Equal("{Binding PortraitDisplayHeight}", GetAttribute(FindNamedElement(document, "CalculatorDisplayRow"), "Height"));
        Assert.Equal("{Binding PortraitKeypadRowGap}", GetAttribute(FindNamedElement(document, "CalculatorDisplayGapRow"), "Height"));
        Assert.Equal("{Binding PortraitKeypadRowGap}", GetAttribute(FindNamedElement(document, "CalculatorToolbarGapRow"), "Height"));
        Assert.Equal("0", GetAttribute(FindNamedElement(document, "CalculatorScientificRow"), "Height"));
        Assert.Equal("0", GetAttribute(FindNamedElement(document, "CalculatorScientificGapRow"), "Height"));
    }

    [Fact]
    public void LandscapeCalculatorUsesFullWidthDisplayAboveSingleFunctionRow()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "WidthRequest", "-1");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HeightRequest", "{Binding LandscapeDisplayHeight}");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdContent", "RowDefinitions", "1.02*,1,1.15*");
        AssertVisualStateSetter(document, "LcdLandscape", "ExpressionEntry", "Grid.Row", "0");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdDivider", "Grid.Row", "1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Grid.Row", "2");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "Grid.RowSpan");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "ExpressionEntry", "Entry.FontSize");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "ExpressionEntry", "Entry.Margin");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "Label.FontSize");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Label.VerticalTextAlignment", "Center");
        // 결과 Padding은 code-behind(ApplyLcdResultPadding)가 단독 소유한다. VSM setter는 code-behind보다
        // 우선 적용되어 하단 패딩을 0으로 덮어쓰고 콤마 꼬리를 잘리게 했으므로 없어야 한다.
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "Label.Padding");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Label.Margin", "0");
        AssertVisualStateSetter(document, "LcdLandscape", "MiniHistoryGrid", "IsVisible", "False");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdStatusStrip", "RowDefinitions", "18,18");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdStatusStrip", "ColumnDefinitions", "*,Auto");
        Assert.Contains("AngleModeDisplayText", File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml")), StringComparison.Ordinal);
        AssertVisualStateSetter(document, "LcdLandscape", "LcdMemoryIndicator", "Grid.Row", "1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdMemoryIndicator", "Grid.Column", "1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdMemoryIndicator", "Label.HorizontalTextAlignment", "End");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdAngleIndicator", "Grid.Column", "1");
        Assert.Contains("ApplyLcdStatusStripLayout(isLandscape)", File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs")), StringComparison.Ordinal);
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdContent", "RowDefinitions");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Grid.Row", "3");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdMemoryIndicator", "Grid.Row", "1");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdMemoryIndicator", "Grid.Column", "1");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdMemoryIndicator", "Label.HorizontalTextAlignment", "End");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Label.VerticalTextAlignment", "Center");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdResultLabel", "Label.Padding");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Label.Margin", "0");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "DisplayGlass", "Padding");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdResultLabel", "TranslationY");
        AssertVisualStateSetter(document, "ScientificLandscapeActive", "LandscapeBasicKeypadGrid", "RowSpacing", "0");
        AssertVisualStateSetter(document, "ScientificLandscapeActive", "LandscapeScientificKeypadGrid", "RowSpacing", "0");
        AssertVisualStateSetter(document, "ScientificLandscapeInactive", "LandscapeBasicKeypadGrid", "RowSpacing", "0");
        AssertVisualStateSetter(document, "ScientificLandscapeInactive", "LandscapeScientificKeypadGrid", "RowSpacing", "0");
        // 가로 LCD→첫 행 A gap은 code-behind ApplyLandscapeKeypadStart가 단독 소유한다.
        // VSM에 Margin setter가 재도입되면 SCI 토글/큰 화면 트리거마다 A gap이 0으로 덮이는 회귀가 재발하므로 차단한다.
        AssertVisualStateHasNoSetter(document, "ScientificLandscapeActive", "LandscapeBasicKeypadGrid", "Margin");
        AssertVisualStateHasNoSetter(document, "ScientificLandscapeActive", "LandscapeScientificKeypadGrid", "Margin");
        AssertVisualStateHasNoSetter(document, "ScientificLandscapeInactive", "LandscapeBasicKeypadGrid", "Margin");
        AssertVisualStateHasNoSetter(document, "ScientificLandscapeInactive", "LandscapeScientificKeypadGrid", "Margin");

        var landscapeFunctionPanel = FindNamedElement(document, "LandscapeFunctionPanel");
        var basicKeypad = FindNamedElement(document, "LandscapeBasicKeypadGrid");
        var scientificTopRows = FindNamedElement(document, "LandscapeScientificTopRows");
        Assert.Equal("36", GetAttribute(landscapeFunctionPanel, "RowDefinitions"));
        Assert.Equal("False", GetAttribute(landscapeFunctionPanel, "IsVisible"));
        Assert.Equal("{Binding IsLandscapeBasicMode}", GetAttribute(basicKeypad, "IsVisible"));
        Assert.Equal(18, GetAttribute(basicKeypad, "ColumnDefinitions").Split(',').Length);
        Assert.Equal("0,*,6,*,6,*,6,*,6,*", GetAttribute(basicKeypad, "RowDefinitions"));
        Assert.Equal("*,6,*", GetAttribute(scientificTopRows, "RowDefinitions"));
        Assert.Equal("0", GetAttribute(scientificTopRows, "RowSpacing"));
        Assert.Equal(9, GetAttribute(scientificTopRows, "ColumnDefinitions").Split(',').Length);

        foreach (var automationId in new[]
        {
            "Toolbar_Sci_BasicLandscape",
            "Toolbar_Deg_BasicLandscape",
            "Toolbar_Hist_BasicLandscape",
            "Toolbar_Memo_BasicLandscape",
            "Toolbar_Set_BasicLandscape",
            "Key_Parentheses_TopBasicLandscape",
            "Key_Power_TopBasicLandscape",
            "Key_Sqrt_TopBasicLandscape",
            "Key_Pi_TopBasicLandscape",
        })
        {
            Assert.Same(basicKeypad, FindByAutomationId(document, automationId).Parent);
        }

        foreach (var automationId in new[]
        {
            "Toolbar_Sci_ScientificLandscape",
            "Toolbar_Deg_ScientificLandscape",
            "Toolbar_Hist_ScientificLandscape",
            "Toolbar_Memo_ScientificLandscape",
            "Toolbar_Set_ScientificLandscape",
            "Key_MR_TopScientificLandscape",
            "Key_MAdd_TopScientificLandscape",
            "Key_MSub_TopScientificLandscape",
            "Key_MC_TopScientificLandscape",
        })
        {
            Assert.Same(scientificTopRows, FindByAutomationId(document, automationId).Parent);
        }
    }

    [Fact]
    public void MiniHistoryAvoidsMemoryIndicatorWhileExpressionStaysSingleLine()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var expressionInput = FindNamedElement(document, "ExpressionEntry");
        var memoryIndicator = FindNamedElement(document, "LcdMemoryIndicator");
        var mainPageCode = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));

        Assert.Equal("Entry", expressionInput.Name.LocalName);
        Assert.Equal("1", GetAttribute(memoryIndicator, "MaxLines"));
        Assert.Equal("TailTruncation", GetAttribute(memoryIndicator, "LineBreakMode"));
        Assert.Equal("{Binding LcdMiniHistoryFontSize}", GetAttribute(memoryIndicator, "FontSize"));
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "ExpressionEntry", "Entry.Margin");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "ExpressionEntry", "Entry.Margin");
        Assert.Contains("GetMiniHistoryRightInset()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.LcdMiniHistoryFontSize * 0.7", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("GetLcdStatusStripRowHeight()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("S22UltraSizing.LcdMiniHistoryRowHeightDp * ViewModel.LcdContentScale", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("LcdMemoryIndicator.TranslationY = -2;", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("LcdMemoryIndicator.TranslationY = 0;", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("nameof(MainViewModel.MemoryIndicatorText)", mainPageCode, StringComparison.Ordinal);
    }

    [Fact]
    public void S22CurrentLcdVisualStateValuesStayProtected()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        // Portrait LCD 내부 y는 code-behind가 단독 소유한다. VSM이 다시 설정하면
        // non-S22 scaleY 보정이 캡처 직전에 덮이는 회귀가 재발한다.
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "DisplayGlass", "Padding");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdContent", "RowDefinitions");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdResultLabel", "Label.Padding");
        AssertVisualStateHasNoSetter(document, "LcdPortrait", "LcdResultLabel", "TranslationY");

        // Landscape도 결과 라벨 수직 위치는 code-behind(ApplyLcdContentRows)가 단독 소유한다.
        // 결과는 전 기종을 가로바 하단~LCD 하단 중앙에 맞추므로 VSM이 TranslationY/우측 패딩을
        // 다시 설정하면 그 정렬이 캡처 직전에 덮이는 회귀가 재발한다. (결과 우측 패딩=0, VSM TranslationY 없음)
        AssertVisualStateSetter(document, "LcdLandscape", "DisplayGlass", "Padding", "10,4,10,1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdContent", "RowDefinitions", "1.02*,1,1.15*");
        // 결과 라벨 Padding/TranslationY는 code-behind가 단독 소유(VSM setter가 덮어쓰면 대칭 패딩이
        // 깨져 콤마 꼬리 잘림이 재발한다).
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "Label.Padding");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "TranslationY");

        var mainPageCode = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        Assert.Contains("IsS22NearScale()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("DisplayGlass.Padding = new Thickness(10, Math.Max(0, top), 10, bottom);", mainPageCode, StringComparison.Ordinal);
        // 세로 결과 수직 위치는 중앙 정렬 보정(GetResultInkCenterTranslationY)이 소유한다.
        Assert.Contains("LcdResultLabel.TranslationY = GetResultInkCenterTranslationY()", mainPageCode, StringComparison.Ordinal);
        // 보정은 방향별 폰트 비례 ratio(글래스 창 안쪽 하단 기준, 잘리지 않은 콤마 꼬리 포함 캘리브레이션)
        // + 결과 라벨 상하 패딩(기본 대칭, Tab S9 portrait만 비대칭 shift)이다.
        Assert.Contains("ResultInkCenterCorrectionRatio", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("S22UltraSizing.ResultVerticalPaddingRatio", mainPageCode, StringComparison.Ordinal);
        // 결과 라벨 패딩은 기본적으로 상하 대칭 AA 여백만 담당한다. Tab S9 portrait는 결과 라벨
        // TranslationY/패딩이 큰 픽셀 스냅을 일으켜 가로바만 내려 결과 ink 중심을 맞춘다.
        Assert.Contains("var topPad = basePad;", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("var bottomPad = basePad;", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.UsesTabletPortraitResultPositionCorrection", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("LcdDivider.TranslationY", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("new Thickness(0, Math.Max(0, topPad), 0, Math.Max(0, bottomPad))", mainPageCode, StringComparison.Ordinal);
        Assert.Equal(0.08, ScientificCalculator.Mobile.Services.S22UltraSizing.ResultVerticalPaddingRatio, precision: 2);
        Assert.Equal(0.0, ScientificCalculator.Mobile.Services.S22UltraSizing.TabletPortraitLcdResultPaddingShiftDp, precision: 1);
        Assert.Equal(-6.4, ScientificCalculator.Mobile.Services.S22UltraSizing.TabletPortraitLcdDividerTranslationYDp, precision: 1);
    }

    [Fact]
    public void ResultRightFlushIsDisabledOnLowDensityToPreventRightClipping()
    {
        var mainPageCode = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        // 저밀도(mdpi급)에서는 우측 밀기를 끈다: 420dpi 캘리브레이션 베어링이 mdpi 렌더에서 과소
        // 추정되어 ink 우측이 클립 경계에 flush로 잘렸다(2026-06-12 legacy_mdpi 가로). 안전여백
        // 1~2px 증가 실험으로는 해소되지 않아 저밀도 분기가 필요하다(고밀도는 기존 식 유지 = S22 no-op).
        Assert.Contains("density < S22UltraSizing.ResultRightFlushMinDensity", mainPageCode, StringComparison.Ordinal);
        Assert.Equal(1.5, ScientificCalculator.Mobile.Services.S22UltraSizing.ResultRightFlushMinDensity, precision: 1);
    }

    [Fact]
    public void CompactStandardLcdRowCorrectionIsScopedAwayFromS22AndClassic16By9()
    {
        var mainPageCode = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));

        Assert.Contains("IsCompactStandard20By9Scale()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("!IsS22NearScale()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.Scale.ScaleX >= 0.86", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.Scale.ScaleX <= 0.92", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.Scale.ScaleY >= 0.86", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.Scale.ScaleY <= 0.94", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("screenAspect <= 2.25", mainPageCode, StringComparison.Ordinal);
        // 결과 셀 상단(가로바 위치)에 영향을 주는 compact 전용 row-top 보정만 남는다. 결과 숫자의 수직
        // 위치 per-class 보정(GetPortraitResultTranslationYOffsetDp / IsTall21By9 / IsTallNarrowFold)은
        // 전 기종 공통 중앙 정렬(GetResultInkCenterTranslationY)로 대체되어 제거됐다.
        Assert.Contains("GetPortraitResultTopOffsetDp()", mainPageCode, StringComparison.Ordinal);
        Assert.DoesNotContain("GetPortraitResultTranslationYOffsetDp", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("GetResultInkCenterTranslationY()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("GetCompactStandardLandscapeResultMargin()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("GetLandscapeLcdTopWeight()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("GetLandscapeLcdResultWeight()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("IsTabletLandscapeScale()", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("ViewModel.Scale.ScaleX > 1.5 && ViewModel.Scale.ScaleY > 1.5", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("? S22UltraSizing.TabletLandscapeLcdTopWeight", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("? S22UltraSizing.TabletLandscapeLcdResultWeight", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("new Thickness(0, -1, 0, 1)", mainPageCode, StringComparison.Ordinal);
        Assert.Contains("LcdResultLabel.Margin = new Thickness(0);", mainPageCode, StringComparison.Ordinal);
        Assert.DoesNotContain("TimeSpan.FromMilliseconds(240)", mainPageCode, StringComparison.Ordinal);
    }

    [Fact]
    public void CompactLandscapeKeepsSingleCalculatorLayout()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        // 가로 단일 칼럼 + 디스플레이/키패드가 1열에 정렬되는 기본 Landscape 동작만 검증한다.
        // CompactLandscape 별도 VisualState는 현재 baseline에 존재하지 않으므로 가드하지 않는다.
        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "LandscapeBasicKeypadGrid", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "LandscapeScientificKeypadGrid", "Grid.Column", "0");
    }

    // 2026-05-25: 다음 driver test 들은 stale architecture (CompactPortrait/FoldPortraitSplit/FoldLandscapeSplit VisualState,
    // CalculatorScaleHost 요소, IsFoldPortraitSplit/IsFoldLandscapeSplit 속성)를 가정했으나
    // 현재 baseline (galaxy-s22-ultra-user-2026-05-25)에서는 단일 calculator 레이아웃 + 코드비하인드
    // OnSizeAllocated 기반으로 굳어졌다. 잠긴 baseline이 시각 진실이므로 driver test는 제거한다.
    //   - FoldPortraitStateKeepsSingleCalculatorOnly
    //   - FoldLandscapeStateKeepsSingleCalculatorOnly
    //   - FoldSplitBindingsAreDisabledByViewModelPolicy
    // Fold/Tablet의 단일 calculator 정책 자체는 docs/agents/emulator-loop.md SSOT 9~11장과
    // CLAUDE.md "Fold/Tablet 에서 계산기+히스토리 split을 만들지 않는다" 규칙으로 보장된다.

    [Fact]
    public void MainPageDoesNotApplyDistortingScaleOrRuntimeOverrides()
    {
        // 2026-05-25 baseline 시점에서는 S22 Ultra 실기기 캡처가 시각 진실이고,
        // MainPage.xaml.cs는 MVVM 글루(BindingContext, 오버레이, 라이프사이클)만 들고 있다.
        // 단계 2~6에서 dp가 ViewModel/S22UltraSizing 으로 이전되더라도 MainPage.xaml.cs가
        // 시각 형상을 직접 찌그러뜨리는 패턴을 다시 들이지 않도록, 이 가드만 남겨둔다.
        // (S22UltraSizing 상수 자체는 src/.../Services/S22UltraSizing.cs 에서 별도 검증.)
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));

        Assert.DoesNotContain("CalculatorShell.ScaleX", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CalculatorShell.ScaleY", source, StringComparison.Ordinal);
        Assert.DoesNotContain("GetS22UltraScaleY", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Math.Clamp(height / baseline", source, StringComparison.Ordinal);
    }

    // 2026-05-25: CalculatorShapeElementsAreNamedForIsotropicRuntimeSizing 도 단계 2~6 에서 등장 예정인
    // 명명된 RoundRectangle/Border 요소(CalculatorOuterShape/CalculatorInnerShape/DisplayFrameShape/...)를 가정했으나
    // 현재 baseline은 inline RoundRectangle/Border 그대로 두는 구조라 해당 명명 자체가 없다.
    // 시각 라운드/테두리 보존은 baseline PNG가 보장하므로 driver test는 제거한다.

    [Fact]
    public void CalculatorContentCompactRowsUseBoundDpAndFoldOverrideUsesStars()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var calculatorContent = FindNamedElement(document, "CalculatorContent");

        Assert.Equal("0", GetAttribute(calculatorContent, "RowSpacing"));
        Assert.Equal("0", GetAttribute(calculatorContent, "ColumnSpacing"));
        Assert.Equal("{Binding PortraitDisplayHeight}", GetAttribute(FindNamedElement(document, "CalculatorDisplayRow"), "Height"));
        Assert.Equal("{Binding PortraitKeypadRowGap}", GetAttribute(FindNamedElement(document, "CalculatorDisplayGapRow"), "Height"));
        Assert.Equal("{Binding PortraitToolbarHeight}", GetAttribute(FindNamedElement(document, "CalculatorToolbarRow"), "Height"));
        Assert.Equal("{Binding PortraitKeypadRowGap}", GetAttribute(FindNamedElement(document, "CalculatorToolbarGapRow"), "Height"));
        Assert.Equal("0", GetAttribute(FindNamedElement(document, "CalculatorScientificRow"), "Height"));
        Assert.Equal("0", GetAttribute(FindNamedElement(document, "CalculatorScientificGapRow"), "Height"));
        Assert.Equal("*", GetAttribute(FindNamedElement(document, "CalculatorKeypadRow"), "Height"));

        // 2026-05-26: 메모리 행을 KeypadGrid Row 0으로 흡수. CalculatorContent의 메모리 슬롯(이전 40dp) 제거.
        AssertVisualStateSetter(document, "Portrait", "DisplayPanel", "HeightRequest", "{Binding PortraitDisplayHeight}");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HeightRequest", "{Binding LandscapeDisplayHeight}");

        // DisplayPanel은 MaximumHeightRequest 없이 S22 기준 높이에 화면 ScaleY를 곱한 HeightRequest로만 높이를 정한다.
        var displayPanel = FindNamedElement(document, "DisplayPanel");
        Assert.Null(GetOptionalAttribute(displayPanel, "MaximumHeightRequest"));
    }

    [Fact]
    public void PortraitToolbarUsesS22ScaledBindings()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        foreach (var automationId in new[]
        {
            "Toolbar_Sci",
            "Toolbar_Angle",
            "Toolbar_Hist",
            "Toolbar_Memo",
        })
        {
            var button = FindByAutomationId(document, automationId);
            Assert.Equal("{Binding PortraitToolbarFontSize}", GetAttribute(button, "FontSize"));
            Assert.Equal("0", GetAttribute(button, "MinimumHeightRequest"));
            Assert.Equal("-1", GetAttribute(button, "HeightRequest"));
            Assert.Equal("Fill", GetAttribute(button, "VerticalOptions"));
        }

        var setButton = FindByAutomationId(document, "Toolbar_Set");
        Assert.Equal("{Binding PortraitToolbarSetFontSize}", GetAttribute(setButton, "FontSize"));
        Assert.Equal("0", GetAttribute(setButton, "MinimumHeightRequest"));
        Assert.Equal("-1", GetAttribute(setButton, "HeightRequest"));
        Assert.Equal("Fill", GetAttribute(setButton, "VerticalOptions"));
    }

    [Fact]
    public void LandscapeToolbarUsesS22ScaledBindings()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        foreach (var automationId in new[]
        {
            "Toolbar_Sci_BasicLandscape",
            "Toolbar_Deg_BasicLandscape",
            "Toolbar_Hist_BasicLandscape",
            "Toolbar_Memo_BasicLandscape",
            "Toolbar_Set_BasicLandscape",
            "Toolbar_Sci_ScientificLandscape",
            "Toolbar_Deg_ScientificLandscape",
            "Toolbar_Hist_ScientificLandscape",
            "Toolbar_Memo_ScientificLandscape",
            "Toolbar_Set_ScientificLandscape",
        })
        {
            var button = FindByAutomationId(document, automationId);
            Assert.Equal("{Binding LandscapeToolbarFontSize}", GetAttribute(button, "FontSize"));
            Assert.Equal("0", GetAttribute(button, "MinimumHeightRequest"));
            Assert.Equal("Fill", GetAttribute(button, "VerticalOptions"));
            Assert.Null(GetOptionalAttribute(button, "HeightRequest"));
        }

        foreach (var automationId in new[]
        {
            "Key_Parentheses_TopBasicLandscape",
            "Key_Power_TopBasicLandscape",
            "Key_Sqrt_TopBasicLandscape",
            "Key_Pi_TopBasicLandscape",
        })
        {
            var button = FindByAutomationId(document, automationId);
            Assert.Equal("{Binding LandscapeTopFunctionFontSize}", GetAttribute(button, "FontSize"));
            Assert.Equal("0", GetAttribute(button, "MinimumHeightRequest"));
            Assert.Equal("Fill", GetAttribute(button, "VerticalOptions"));
            Assert.Null(GetOptionalAttribute(button, "HeightRequest"));
        }

        var basicGrid = FindNamedElement(document, "LandscapeBasicKeypadGrid");
        Assert.Equal("0,*,6,*,6,*,6,*,6,*", GetAttribute(basicGrid, "RowDefinitions"));
    }

    [Fact]
    public void LandscapeButtonStylesFillTheirGridRows()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/App.xaml"));

        foreach (var styleKey in new[]
        {
            "LandscapeNumberKeyStyle",
            "LandscapeFunctionKeyStyle",
            "LandscapeOperatorKeyStyle",
            "LandscapeAccentKeyStyle",
            "LandscapeEqualKeyStyle",
        })
        {
            var style = FindStyleByKey(document, styleKey);
            var verticalOptionsSetter = style.Elements()
                .Single(element => element.Name.LocalName == "Setter"
                    && GetOptionalAttribute(element, "Property") == "VerticalOptions");

            Assert.Equal("Fill", GetAttribute(verticalOptionsSetter, "Value"));
        }
    }

    [Fact]
    public void MemoryButtonsUseDedicatedButtonStyleWithoutRecoloringMemoryIndicator()
    {
        var page = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var app = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/App.xaml"));
        var theme = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Resources/Themes/ClassicGreen.xaml"));

        AssertStyleSetter(app, "ClassicMemoryKeyStyle", "TextColor", "{DynamicResource ButtonTextLight}");
        AssertStyleSetter(app, "ClassicMemoryKeyStyle", "Background", "{DynamicResource ClassicMemoryKeyBrush}");
        AssertStyleSetter(app, "ClassicMemoryKeyStyle", "BorderColor", "{DynamicResource MemoryKey}");
        AssertStyleSetter(app, "LandscapeMemoryKeyStyle", "TextColor", "{DynamicResource ButtonTextLight}");
        AssertStyleSetter(app, "LandscapeMemoryKeyStyle", "Background", "{DynamicResource ClassicMemoryKeyBrush}");
        AssertStyleSetter(app, "LandscapeMemoryKeyStyle", "BorderColor", "{DynamicResource MemoryKey}");
        Assert.NotNull(theme.Descendants().SingleOrDefault(element => GetOptionalAttribute(element, "Key") == "MemoryKey"));
        Assert.NotNull(theme.Descendants().SingleOrDefault(element => GetOptionalAttribute(element, "Key") == "ClassicMemoryKeyBrush"));

        foreach (var automationId in new[] { "Key_MR", "Key_MAdd", "Key_MSub", "Key_MC" })
        {
            Assert.Equal("{StaticResource ClassicMemoryKeyStyle}", GetAttribute(FindByAutomationId(page, automationId), "Style"));
        }

        foreach (var automationId in new[] { "Key_MAdd_BasicLandscape", "Key_MR_BasicLandscape", "Key_MSub_BasicLandscape", "Key_MC_BasicLandscape" })
        {
            Assert.Equal("{StaticResource LandscapeMemoryKeyStyle}", GetAttribute(FindByAutomationId(page, automationId), "Style"));
        }

        foreach (var automationId in new[] { "Key_MR_TopScientificLandscape", "Key_MAdd_TopScientificLandscape", "Key_MSub_TopScientificLandscape", "Key_MC_TopScientificLandscape" })
        {
            Assert.Equal("{StaticResource ClassicMemoryKeyStyle}", GetAttribute(FindByAutomationId(page, automationId), "Style"));
        }

        Assert.Equal("{DynamicResource DisplayText}", GetAttribute(FindNamedElement(page, "LcdMemoryIndicator"), "TextColor"));
        Assert.Equal("{StaticResource ClassicToolbarKeyStyle}", GetAttribute(FindByAutomationId(page, "Toolbar_Memo_BasicLandscape"), "Style"));
        Assert.Equal("{StaticResource ClassicToolbarKeyStyle}", GetAttribute(FindByAutomationId(page, "Toolbar_Memo_ScientificLandscape"), "Style"));
    }

    [Fact]
    public void LargeScreenStatesKeepCalculatorOnlyWithoutSplitPanel()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertVisualStateSetter(document, "PhoneScreen", "LargeScreenSidePanel", "IsVisible", "False");
        AssertVisualStateSetter(document, "LargeScreen", "LargeScreenSidePanel", "IsVisible", "False");
        AssertVisualStateSetter(document, "LargeScreen", "LargeScreenHost", "ColumnDefinitions", "*,0");
        AssertVisualStateSetter(document, "LargeScreen", "LargeScreenHost", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "LargeScreen", "CalculatorShell", "MaximumWidthRequest", "10000");
        AssertVisualStateSetter(document, "LargeScreen", "CalculatorShell", "WidthRequest", "-1");
        AssertVisualStateSetter(document, "LargeScreen", "CalculatorShell", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "LargeLandscape", "LargeScreenSidePanel", "IsVisible", "False");
        AssertVisualStateSetter(document, "LargeLandscape", "LargeScreenHost", "ColumnDefinitions", "*,0");
        AssertVisualStateSetter(document, "LargeLandscape", "LargeScreenHost", "ColumnSpacing", "0");
        AssertVisualStateSetter(document, "LargeLandscape", "LargeScreenHost", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "LargeLandscape", "CalculatorShell", "MaximumWidthRequest", "10000");
        AssertVisualStateSetter(document, "LargeLandscape", "CalculatorShell", "WidthRequest", "-1");
        AssertVisualStateSetter(document, "LargeLandscape", "CalculatorShell", "HorizontalOptions", "Fill");

        Assert.NotNull(FindByAutomationId(document, "LargePanel_HistoryTitle"));
        Assert.NotNull(FindByAutomationId(document, "LargePanel_RecentHistory"));
        Assert.NotNull(FindByAutomationId(document, "LargePanel_MemoTitle"));
        Assert.NotNull(FindByAutomationId(document, "LargePanel_CurrentMemo"));
        Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "Name") == "HistoryOverlay");
        Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "AutomationId") == "History_EditNoteButton");
    }

    [Fact]
    public void LandscapeKeypadUsesBasicSixColumnsAndScientificIncludesAllKeys()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var basicKeypad = FindNamedElement(document, "LandscapeBasicKeypadGrid");
        var scientificKeypad = FindNamedElement(document, "LandscapeScientificKeypadGrid");
        var scientificTopRows = FindNamedElement(document, "LandscapeScientificTopRows");
        var scientificMainRows = FindNamedElement(document, "LandscapeScientificMainRows");

        Assert.Equal("{Binding IsLandscapeBasicMode}", GetAttribute(basicKeypad, "IsVisible"));
        Assert.Equal("{Binding IsLandscapeScientificMode}", GetAttribute(scientificKeypad, "IsVisible"));
        Assert.Equal("0,*,6,*,6,*,6,*,6,*", GetAttribute(basicKeypad, "RowDefinitions"));
        Assert.Equal("0,2*,6,*,6,*,6,*", GetAttribute(scientificKeypad, "RowDefinitions"));
        Assert.Equal(18, GetAttribute(basicKeypad, "ColumnDefinitions").Split(',').Length);
        Assert.Equal("*,6,*", GetAttribute(scientificTopRows, "RowDefinitions"));
        Assert.Equal("*,6,*,6,*", GetAttribute(scientificMainRows, "RowDefinitions"));
        Assert.Equal(9, GetAttribute(scientificTopRows, "ColumnDefinitions").Split(',').Length);
        Assert.Equal(8, GetAttribute(scientificMainRows, "ColumnDefinitions").Split(',').Length);
        // 2026-05-29: ColumnSpacing 고정값 8 → MainViewModel.LandscapeKeypadColumnGap 바인딩(baseline 8.0dp × ScaleX).
        Assert.Equal("{Binding LandscapeKeypadColumnGap}", GetAttribute(basicKeypad, "ColumnSpacing"));
        Assert.Equal("0", GetAttribute(basicKeypad, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificKeypad, "ColumnSpacing"));
        Assert.Equal("0", GetAttribute(scientificKeypad, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificTopRows, "ColumnSpacing"));
        Assert.Equal("0", GetAttribute(scientificTopRows, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificMainRows, "ColumnSpacing"));
        Assert.Equal("0", GetAttribute(scientificMainRows, "RowSpacing"));

        foreach (var element in scientificTopRows.Descendants()
            .Where(element => GetOptionalAttribute(element, "AutomationId")?.EndsWith("_Landscape", StringComparison.Ordinal) == true ||
                GetOptionalAttribute(element, "AutomationId")?.EndsWith("_TopScientificLandscape", StringComparison.Ordinal) == true))
        {
            Assert.Contains(GetAttribute(element, "Grid.Row"), new[] { "0", "2" });
            Assert.InRange(int.Parse(GetAttribute(element, "Grid.Column"), System.Globalization.CultureInfo.InvariantCulture), 0, 8);
        }

        foreach (var element in scientificMainRows.Descendants()
            .Where(element => GetOptionalAttribute(element, "AutomationId")?.EndsWith("_Landscape", StringComparison.Ordinal) == true))
        {
            Assert.Contains(GetAttribute(element, "Grid.Row"), new[] { "0", "2", "4" });
            Assert.InRange(int.Parse(GetAttribute(element, "Grid.Column"), System.Globalization.CultureInfo.InvariantCulture), 0, 7);
        }

        foreach (var automationId in new[]
        {
            "Key_Sin_Landscape",
            "Key_Cos_Landscape",
            "Key_Tan_Landscape",
            "Key_Log_Landscape",
            "Key_Ln_Landscape",
            "Key_Second_Landscape",
            "Key_Square_Landscape",
            "Key_Reciprocal_Landscape",
            "Key_Factorial_Landscape",
        })
        {
            Assert.Same(scientificTopRows, FindByAutomationId(document, automationId).Parent);
        }

        foreach (var automationId in new[]
        {
            "Key_Ans_Landscape",
            "Key_Parentheses_Landscape",
            "Key_Power_Landscape",
            "Key_Sqrt_Landscape",
            "Key_Pi_Landscape",
        })
        {
            Assert.Same(scientificMainRows, FindByAutomationId(document, automationId).Parent);
        }

        Assert.DoesNotContain(basicKeypad.Descendants(), element => GetOptionalAttribute(element, "Text") is "sin" or "cos" or "tan" or "log" or "ln" or "2nd");
        AssertGridPosition(document, "Toolbar_Sci_BasicLandscape", "1", "0");
        AssertGridPosition(document, "Key_7_BasicLandscape", "3", "0");
        AssertGridPosition(document, "Key_8_BasicLandscape", "3", "3");
        AssertGridPosition(document, "Key_9_BasicLandscape", "3", "6");
        AssertGridPosition(document, "Key_MAdd_BasicLandscape", "3", "9");
        AssertGridPosition(document, "Key_MR_BasicLandscape", "3", "12");
        AssertGridPosition(document, "Key_Divide_BasicLandscape", "7", "12");
        AssertGridPosition(document, "Key_Multiply_BasicLandscape", "9", "12");
        AssertGridPosition(document, "Key_Equals_BasicLandscape", "7", "15");
        Assert.Equal("3", GetAttribute(FindByAutomationId(document, "Key_Equals_BasicLandscape"), "Grid.RowSpan"));
        Assert.Equal("3", GetAttribute(FindByAutomationId(document, "Key_Equals_BasicLandscape"), "Grid.ColumnSpan"));
        AssertLandscapeEqualsLabelInset(document, "Key_Equals_BasicLandscape");
        AssertGridPosition(document, "Toolbar_Sci_ScientificLandscape", "0", "0");
        AssertGridPosition(document, "Toolbar_Deg_ScientificLandscape", "0", "1");
        AssertGridPosition(document, "Toolbar_Hist_ScientificLandscape", "0", "2");
        AssertGridPosition(document, "Toolbar_Memo_ScientificLandscape", "0", "3");
        AssertGridPosition(document, "Toolbar_Set_ScientificLandscape", "0", "4");
        AssertGridPosition(document, "Key_MR_TopScientificLandscape", "0", "5");
        AssertGridPosition(document, "Key_MAdd_TopScientificLandscape", "0", "6");
        AssertGridPosition(document, "Key_MSub_TopScientificLandscape", "0", "7");
        AssertGridPosition(document, "Key_MC_TopScientificLandscape", "0", "8");
        AssertGridPosition(document, "Key_Sin_Landscape", "2", "0");
        AssertGridPosition(document, "Key_Ln_Landscape", "2", "4");
        AssertGridPosition(document, "Key_Square_Landscape", "2", "5");
        AssertGridPosition(document, "Key_Reciprocal_Landscape", "2", "6");
        AssertGridPosition(document, "Key_Factorial_Landscape", "2", "7");
        AssertGridPosition(document, "Key_Second_Landscape", "2", "8");
        AssertGridPosition(document, "Key_7_Landscape", "0", "0");
        AssertGridPosition(document, "Key_Backspace_Landscape", "0", "3");
        AssertGridPosition(document, "Key_Parentheses_Landscape", "0", "4");
        AssertGridPosition(document, "Key_Power_Landscape", "0", "5");
        AssertGridPosition(document, "Key_Sqrt_Landscape", "0", "6");
        AssertGridPosition(document, "Key_Pi_Landscape", "0", "7");
        AssertGridPosition(document, "Key_Clear_Landscape", "2", "7");
        AssertGridPosition(document, "Key_Ans_Landscape", "4", "6");
        AssertGridPosition(document, "Key_Equals_Landscape", "4", "7");
        Assert.Null(GetOptionalAttribute(FindByAutomationId(document, "Key_Equals_Landscape"), "Grid.ColumnSpan"));
        AssertScientificLandscapeEqualsLabelCentered(document);

        foreach (var automationId in new[]
        {
            "Toolbar_Sci_ScientificLandscape",
            "Toolbar_Deg_ScientificLandscape",
            "Toolbar_Hist_ScientificLandscape",
            "Toolbar_Memo_ScientificLandscape",
            "Toolbar_Set_ScientificLandscape",
            "Key_MR_TopScientificLandscape",
            "Key_MAdd_TopScientificLandscape",
            "Key_MSub_TopScientificLandscape",
            "Key_MC_TopScientificLandscape",
        })
        {
            AssertFlexibleScientificLandscapeButton(document, automationId);
        }

        foreach (var automationId in new[]
        {
            "Key_Sin_Landscape",
            "Key_Cos_Landscape",
            "Key_Tan_Landscape",
            "Key_Log_Landscape",
            "Key_Ln_Landscape",
            "Key_Square_Landscape",
            "Key_Reciprocal_Landscape",
            "Key_Factorial_Landscape",
            "Key_Second_Landscape",
        })
        {
            AssertFlexibleScientificLandscapeButton(document, automationId);
        }
    }

    [Fact]
    public void LcdResultUsesReadableFontForErrorText()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var resultLabel = FindNamedElement(document, "LcdResultLabel");
        var errorTrigger = resultLabel.Descendants()
            .Single(element =>
                element.Name.LocalName == "DataTrigger" &&
                GetOptionalAttribute(element, "Binding") == "{Binding IsError}" &&
                GetOptionalAttribute(element, "Value") == "True");

        Assert.Equal("{StaticResource LcdResultFont}", GetAttribute(resultLabel, "FontFamily"));
        AssertDataTriggerSetter(errorTrigger, "TextColor", "{DynamicResource DangerText}");
        AssertDataTriggerSetter(errorTrigger, "FontFamily", "{StaticResource KeyLabelFont}");
    }

    [Fact]
    public void BrushedAluminumScientificKeysUseDarkMetalForLightLabels()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Resources/Themes/BrushedAluminum.xaml"));
        var scientificBrush = document.Descendants()
            .Single(element =>
                element.Name.LocalName == "LinearGradientBrush" &&
                GetOptionalAttribute(element, "Key") == "ClassicScientificKeyBrush");

        var stopLuminances = scientificBrush.Elements()
            .Where(element => element.Name.LocalName == "GradientStop")
            .Select(element => GetRelativeLuminance(GetAttribute(element, "Color")))
            .ToArray();

        Assert.All(stopLuminances, luminance => Assert.True(
            luminance <= 0.25,
            $"Scientific key stops should stay dark enough for white labels; found luminance {luminance:0.000}."));
    }

    [Fact]
    public void PortraitBasicModeExpandsNonEqualButtonsOnly()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        // 2026-05-26: 메모리 행을 KeypadGrid Row 0으로 흡수. CalculatorContent의 메모리 슬롯 제거,
        // KeypadGrid는 7개 버튼 행 사이에 명시 C gap row를 두고, 메모리+키패드 모든 버튼 행 동일 높이 보장.
        // PortraitMemoryPanel은 제거됨 — 관련 setter 어셔션도 삭제.
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "CalculatorContent", "RowSpacing", "0");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "Grid.Row", "6");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "RowDefinitions", "*,4,*,4,*,4,*,4,*,4,*,4,*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "RowSpacing", "0");
        // 2026-05-29: KeypadGrid ColumnSpacing setter 제거됨 (기본 binding PortraitKeypadColumnGap이 모든 mode 처리).
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "CalculatorContent", "RowSpacing", "0");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "Grid.Row", "6");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "RowDefinitions", "*,4,*,4,*,4,*,4,*,4,*,4,*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "RowSpacing", "0");
        // 2026-05-29: KeypadGrid/PortraitScientificPanel ColumnSpacing setter 제거 — 기본 binding(PortraitKeypadColumnGap) 처리.
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "PortraitScientificPanel", "RowSpacing", "0");
        AssertVisualStateHasNoSetter(document, "PortraitBasicButtonsLandscapeReset", "CalculatorContent", "RowDefinitions");

        foreach (var automationId in new[] { "Key_MR", "Key_MAdd", "Key_MSub", "Key_MC" })
        {
            Assert.Equal(automationId, GetAttribute(FindByAutomationId(document, automationId), "Name"));
            AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", automationId, "MinimumHeightRequest", "0");
            AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", automationId, "HeightRequest", "-1");
            AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", automationId, "MinimumHeightRequest", "0");
            AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", automationId, "HeightRequest", "-1");
        }

        foreach (var automationId in new[]
        {
            "Key_Parentheses",
            "Key_Power",
            "Key_Sqrt",
            "Key_Pi",
            "Key_Clear",
            "Key_Backspace",
            "Key_Percent",
            "Key_Divide",
            "Key_7",
            "Key_8",
            "Key_9",
            "Key_Multiply",
            "Key_4",
            "Key_5",
            "Key_6",
            "Key_Minus",
            "Key_1",
            "Key_2",
            "Key_3",
            "Key_0",
            "Key_Decimal",
            "Key_Plus",
        })
        {
            Assert.Equal(automationId, GetAttribute(FindByAutomationId(document, automationId), "Name"));
            AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", automationId, "HeightRequest", "-1");
            AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", automationId, "HeightRequest", "-1");
        }

        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "Key_Equals", "MinimumHeightRequest", "0");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "Key_Equals", "HeightRequest", "-1");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "Key_Equals", "MinimumHeightRequest", "0");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "Key_Equals", "HeightRequest", "-1");
    }

    [Fact]
    public void SecondModeButtonsUseReadableLabelAndStateEmphasis()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertSecondModeButton(document, "Key_Second", 16);
        AssertSecondModeButton(document, "Key_Second_Landscape", 15);

        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.Background", "{DynamicResource SecondModeKeyBrush}");
        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.BorderColor", "{DynamicResource ScientificKey}");
        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.BorderWidth", "{Binding ActiveSecondModeBorderWidth}");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.Background", "{DynamicResource ClassicToolbarKeyBrush}");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.BorderColor", "{DynamicResource ButtonTextLight}");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.BorderWidth", "{Binding InactiveSecondModeBorderWidth}");

        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.Background", "{DynamicResource SecondModeKeyBrush}");
        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.BorderColor", "{DynamicResource ScientificKey}");
        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.BorderWidth", "{Binding ActiveSecondModeBorderWidth}");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.Background", "{DynamicResource ClassicToolbarKeyBrush}");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.BorderColor", "{DynamicResource ButtonTextLight}");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.BorderWidth", "{Binding InactiveSecondModeBorderWidth}");
    }

    [Fact]
    public void CalculatorButtonFontAuditExcludesLcdAndKeepsSmallLabelsReadable()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var auditedButtons = new (string AutomationId, double MinimumFontSize)[]
        {
            ("Key_MR", 17),
            ("Key_MAdd", 17),
            ("Key_MSub", 17),
            ("Key_MC", 17),
            ("Key_Sin", 16),
            ("Key_Cos", 16),
            ("Key_Tan", 16),
            ("Key_Log", 16),
            ("Key_Ln", 16),
            ("Key_Second", 16),
            ("Key_Square", 16),
            ("Key_Reciprocal", 16),
            ("Key_Factorial", 17),
            ("Key_Ans", 16),
            ("Toolbar_Sci_BasicLandscape", 13),
            ("Toolbar_Memo_BasicLandscape", 13),
            ("Key_Parentheses_TopBasicLandscape", 17),
            ("Key_Power_TopBasicLandscape", 17),
            ("Key_Sqrt_TopBasicLandscape", 17),
            ("Key_Pi_TopBasicLandscape", 17),
            ("Key_MAdd_BasicLandscape", 16),
            ("Key_MR_BasicLandscape", 16),
            ("Key_MSub_BasicLandscape", 16),
            ("Key_MC_BasicLandscape", 16),
            ("Toolbar_Sci_ScientificLandscape", 13),
            ("Toolbar_Memo_ScientificLandscape", 13),
            ("Key_MR_TopScientificLandscape", 16),
            ("Key_MAdd_TopScientificLandscape", 16),
            ("Key_MSub_TopScientificLandscape", 16),
            ("Key_MC_TopScientificLandscape", 16),
            ("Key_Sin_Landscape", 15),
            ("Key_Cos_Landscape", 15),
            ("Key_Tan_Landscape", 15),
            ("Key_Log_Landscape", 15),
            ("Key_Ln_Landscape", 15),
            ("Key_Square_Landscape", 15),
            ("Key_Reciprocal_Landscape", 15),
            ("Key_Factorial_Landscape", 15),
            ("Key_Second_Landscape", 15),
            ("Key_Ans_Landscape", 16),
        };

        Assert.DoesNotContain(auditedButtons, button => button.AutomationId is "ExpressionEntry" or "LcdResultLabel");

        foreach (var (automationId, minimumFontSize) in auditedButtons)
        {
            AssertButtonFontAtLeast(document, automationId, minimumFontSize);
        }

        foreach (var automationId in new[]
        {
            "Key_Sin_Landscape",
            "Key_Cos_Landscape",
            "Key_Tan_Landscape",
            "Key_Log_Landscape",
            "Key_Ln_Landscape",
            "Key_Square_Landscape",
            "Key_Reciprocal_Landscape",
            "Key_Factorial_Landscape",
        })
        {
            Assert.Equal("Bold", GetAttribute(FindByAutomationId(document, automationId), "FontAttributes"));
        }
    }

    [Fact]
    public void HistoryInlineActionButtonsHaveLargeTouchTargets()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Views/HistoryOverlayView.xaml"));
        var buttons = document.Descendants()
            .Where(element => element.Name.LocalName == "Button")
            .ToList();

        var editButton = FindButton(buttons, "History_EditNoteButton");
        var deleteButton = FindButton(buttons, "History_DeleteButton");

        AssertLargeTouchTarget(editButton);
        AssertLargeTouchTarget(deleteButton);
    }

    [Fact]
    public void HistoryRowsPinActionsRightAndAllowLongContent()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Views/HistoryOverlayView.xaml"));
        var rowLayout = FindNamedElement(document, "HistoryRowLayout");
        var contentStack = FindNamedElement(document, "HistoryRowContent");
        var actionPanel = FindNamedElement(document, "HistoryRowActions");
        var expression = FindNamedElement(document, "HistoryRowExpression");
        var result = FindNamedElement(document, "HistoryRowResult");
        var note = FindNamedElement(document, "HistoryRowNote");
        var editButton = FindByAutomationId(document, "History_EditNoteButton");
        var deleteButton = FindByAutomationId(document, "History_DeleteButton");

        Assert.Equal("*,Auto", GetAttribute(rowLayout, "ColumnDefinitions"));
        Assert.Equal("0", GetAttribute(contentStack, "Grid.Column"));
        Assert.Equal("1", GetAttribute(actionPanel, "Grid.Column"));
        Assert.Equal("End", GetAttribute(actionPanel, "HorizontalOptions"));
        Assert.Equal("2", GetAttribute(expression, "MaxLines"));
        Assert.Equal("2", GetAttribute(result, "MaxLines"));
        Assert.Equal("2", GetAttribute(note, "MaxLines"));
        Assert.Equal("End", GetAttribute(editButton, "HorizontalOptions"));
        Assert.Equal("End", GetAttribute(deleteButton, "HorizontalOptions"));
    }

    [Fact]
    public void MainPageDefersExpandedHistoryOverlay()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        Assert.Equal("Grid", FindNamedElement(document, "OverlayHost").Name.LocalName);
        Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "Name") == "HistoryOverlay");
        Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "AutomationId") == "History_EditNoteButton");
    }

    [Fact]
    public void MainPageDefersCoachmarkOverlay()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var coachmarkDocument = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Views/CoachmarkOverlayView.xaml"));

        Assert.Equal("Grid", FindNamedElement(document, "OverlayHost").Name.LocalName);
        Assert.DoesNotContain(document.Descendants(), element => GetOptionalAttribute(element, "AutomationId") == "CoachmarkOverlay");
        Assert.Equal("CoachmarkOverlay", GetAttribute(coachmarkDocument.Root!, "AutomationId"));
        Assert.NotNull(coachmarkDocument.Descendants().SingleOrDefault(element => GetOptionalAttribute(element, "AutomationId") == "Coachmark_Got_It"));
    }

    [Fact]
    public void CoachmarkResourcesDoNotMixKoreanIntoEnglishCopy()
    {
        var resources = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Resources/Strings/AppResources.resx"));

        foreach (var value in GetResourceValues(resources, "Coach_Title", "Coach_Hint1", "Coach_Hint2", "Coach_Hint3", "Coach_GotIt"))
        {
            Assert.DoesNotContain(value, character => character is >= '\uAC00' and <= '\uD7A3');
        }
    }

    [Fact]
    public void KoreanCoachmarkResourcesStayLocalized()
    {
        var resources = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Resources/Strings/AppResources.ko.resx"));

        Assert.Contains("환영합니다", GetResourceValue(resources, "Coach_Title"), StringComparison.Ordinal);
        Assert.Contains("기록", GetResourceValue(resources, "Coach_Hint2"), StringComparison.Ordinal);
        Assert.Contains("설정", GetResourceValue(resources, "Coach_Hint3"), StringComparison.Ordinal);
        Assert.Equal("확인", GetResourceValue(resources, "Coach_GotIt"));
    }

    private static void AssertVisualStateSetter(
        XDocument document,
        string stateName,
        string targetName,
        string propertyName,
        string expectedValue)
    {
        var state = document.Descendants()
            .Single(element =>
                element.Name.LocalName == "VisualState" &&
                GetOptionalAttribute(element, "Name") == stateName);

        var setter = state.Descendants()
            .Single(element =>
                element.Name.LocalName == "Setter" &&
                GetOptionalAttribute(element, "TargetName") == targetName &&
                GetOptionalAttribute(element, "Property") == propertyName);

        Assert.Equal(expectedValue, GetAttribute(setter, "Value"));
    }

    private static void AssertVisualStateHasNoSetter(
        XDocument document,
        string stateName,
        string targetName,
        string propertyName)
    {
        var state = document.Descendants()
            .Single(element =>
                element.Name.LocalName == "VisualState" &&
                GetOptionalAttribute(element, "Name") == stateName);

        Assert.DoesNotContain(state.Descendants(), element =>
            element.Name.LocalName == "Setter" &&
            GetOptionalAttribute(element, "TargetName") == targetName &&
            GetOptionalAttribute(element, "Property") == propertyName);
    }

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

    private static void AssertDataTriggerSetter(XElement trigger, string propertyName, string expectedValue)
    {
        var setter = trigger.Descendants()
            .Single(element =>
                element.Name.LocalName == "Setter" &&
                GetOptionalAttribute(element, "Property") == propertyName);

        Assert.Equal(expectedValue, GetAttribute(setter, "Value"));
    }

    private static void AssertGridPosition(
        XDocument document,
        string automationId,
        string expectedRow,
        string expectedColumn)
    {
        var element = FindByAutomationId(document, automationId);

        Assert.Equal(expectedRow, GetAttribute(element, "Grid.Row"));
        Assert.Equal(expectedColumn, GetAttribute(element, "Grid.Column"));
    }

    private static void AssertSecondModeButton(XDocument document, string automationId, double minimumFontSize)
    {
        var button = FindByAutomationId(document, automationId);

        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal("2ND", GetAttribute(button, "Text"));
        Assert.Equal("2nd", GetAttribute(button, "CommandParameter"));
        Assert.Equal("Bold", GetAttribute(button, "FontAttributes"));
        AssertButtonFontAtLeast(document, automationId, minimumFontSize);
    }

    private static void AssertButtonFontAtLeast(XDocument document, string automationId, double minimumFontSize)
    {
        var button = FindByAutomationId(document, automationId);

        Assert.Equal("Button", button.Name.LocalName);
        var fontSize = GetAttribute(button, "FontSize");
        if (fontSize.StartsWith("{Binding ", StringComparison.Ordinal))
        {
            Assert.Contains(fontSize, new[]
            {
                "{Binding PortraitToolbarFontSize}",
                "{Binding PortraitToolbarSetFontSize}",
                "{Binding LandscapeToolbarFontSize}",
                "{Binding LandscapeTopFunctionFontSize}",
                "{Binding KeyActionFontSize}",
                "{Binding PortraitScientificKeyFontSize}",
                "{Binding PortraitScientificFactorialFontSize}",
                "{Binding LandscapeKeySmallFunctionFontSize}",
                "{Binding LandscapeScientificKeyFontSize}",
            });
            return;
        }

        Assert.True(
            double.Parse(fontSize, CultureInfo.InvariantCulture) >= minimumFontSize,
            $"{automationId} should use FontSize >= {minimumFontSize}.");
    }

    private static void AssertFlexibleScientificLandscapeButton(XDocument document, string automationId)
    {
        var button = FindByAutomationId(document, automationId);

        // 2026-05-25 baseline: scientific landscape 버튼은 MinimumHeightRequest=0 + VerticalOptions=Fill로
        // 동일 높이를 부모 그리드의 row 분배에만 의존시킨다. 44dp 보장은 baseline PNG와 CLAUDE.md "=" 제외
        // 동일 높이 규칙으로 시각 검증한다.
        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal(0, GetDoubleAttribute(button, "MinimumHeightRequest"));
        Assert.Equal("Fill", GetAttribute(button, "VerticalOptions"));
        Assert.Null(GetOptionalAttribute(button, "HeightRequest"));
    }

    private static void AssertLandscapeEqualsLabelInset(XDocument document, string automationId)
    {
        var button = FindByAutomationId(document, automationId);

        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal("0,0,0,6", GetAttribute(button, "Padding"));
        Assert.Null(GetOptionalAttribute(button, "TranslationY"));
    }

    private static void AssertScientificLandscapeEqualsLabelCentered(XDocument document)
    {
        var button = FindByAutomationId(document, "Key_Equals_Landscape");
        var label = FindByAutomationId(document, "Key_Equals_Landscape_Label");
        var ansButton = FindByAutomationId(document, "Key_Ans_Landscape");

        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal(GetAttribute(ansButton, "Grid.Row"), GetAttribute(button, "Grid.Row"));
        Assert.Null(GetOptionalAttribute(button, "Text"));
        Assert.Null(GetOptionalAttribute(button, "Padding"));
        Assert.Null(GetOptionalAttribute(button, "TranslationY"));
        Assert.Null(GetOptionalAttribute(ansButton, "TranslationY"));

        Assert.Equal("Label", label.Name.LocalName);
        Assert.Equal("=", GetAttribute(label, "Text"));
        Assert.Equal("True", GetAttribute(label, "InputTransparent"));
        Assert.Equal("Center", GetAttribute(label, "HorizontalTextAlignment"));
        Assert.Equal("Center", GetAttribute(label, "VerticalTextAlignment"));
        Assert.Equal("-6", GetAttribute(label, "TranslationY"));
        Assert.Equal(GetAttribute(button, "Grid.Row"), GetAttribute(label, "Grid.Row"));
        Assert.Equal(GetAttribute(button, "Grid.Column"), GetAttribute(label, "Grid.Column"));
    }

    private static XElement FindNamedElement(XDocument document, string name)
    {
        var element = document.Descendants()
            .SingleOrDefault(element => GetOptionalAttribute(element, "Name") == name);

        Assert.NotNull(element);
        return element;
    }

    private static XElement FindByAutomationId(XDocument document, string automationId)
    {
        var element = document.Descendants()
            .SingleOrDefault(element => GetOptionalAttribute(element, "AutomationId") == automationId);

        Assert.NotNull(element);
        return element;
    }

    private static XElement FindButton(IEnumerable<XElement> buttons, string automationId)
    {
        var button = buttons.SingleOrDefault(element =>
            element.Attributes().Any(attribute =>
                attribute.Name.LocalName == "AutomationId" &&
                attribute.Value == automationId));

        Assert.NotNull(button);
        return button;
    }

    private static void AssertLargeTouchTarget(XElement button)
    {
        Assert.True(
            GetDoubleAttribute(button, "MinimumWidthRequest") >= 64,
            $"{GetAutomationId(button)} should have at least 64dp touch width.");
        Assert.True(
            GetDoubleAttribute(button, "MinimumHeightRequest") >= 64,
            $"{GetAutomationId(button)} should have at least 64dp touch height.");
    }

    private static double GetDoubleAttribute(XElement element, string name)
    {
        var value = element.Attributes()
            .Single(attribute => attribute.Name.LocalName == name)
            .Value;

        return double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static double GetRelativeLuminance(string hexColor)
    {
        Assert.StartsWith("#", hexColor, StringComparison.Ordinal);
        Assert.Equal(7, hexColor.Length);

        var red = GetLinearColorChannel(hexColor[1..3]);
        var green = GetLinearColorChannel(hexColor[3..5]);
        var blue = GetLinearColorChannel(hexColor[5..7]);

        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }

    private static double GetLinearColorChannel(string hexPair)
    {
        var channel = int.Parse(hexPair, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture) / 255d;

        return channel <= 0.03928
            ? channel / 12.92
            : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    private static string GetAttribute(XElement element, string name)
    {
        var value = GetOptionalAttribute(element, name);

        Assert.NotNull(value);
        return value;
    }

    private static IEnumerable<string> GetResourceValues(XDocument document, params string[] names)
    {
        foreach (var name in names)
        {
            yield return GetResourceValue(document, name);
        }
    }

    private static string GetResourceValue(XDocument document, string name)
    {
        return document.Root!.Elements("data")
            .Single(element => GetOptionalAttribute(element, "name") == name)
            .Element("value")!
            .Value;
    }

    private static string? GetOptionalAttribute(XElement element, string name) =>
        element.Attributes()
            .SingleOrDefault(attribute => attribute.Name.LocalName == name)
            ?.Value;

    private static string GetAutomationId(XElement element) =>
        element.Attributes().Single(attribute => attribute.Name.LocalName == "AutomationId").Value;

    private static XElement FindStyleByKey(XDocument document, string key) =>
        document.Descendants()
            .Single(element => element.Name.LocalName == "Style"
                && GetOptionalAttribute(element, "Key") == key);

    private static void AssertStyleSetter(XDocument document, string styleKey, string propertyName, string expectedValue)
    {
        var style = FindStyleByKey(document, styleKey);
        var setter = style.Elements()
            .Single(element => element.Name.LocalName == "Setter"
                && GetOptionalAttribute(element, "Property") == propertyName);

        Assert.Equal(expectedValue, GetAttribute(setter, "Value"));
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find {relativePath} from {AppContext.BaseDirectory}.");
    }
}
