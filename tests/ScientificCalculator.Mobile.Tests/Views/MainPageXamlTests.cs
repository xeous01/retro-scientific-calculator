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

        Assert.Equal("0", GetAttribute(rootGrid, "Padding"));
        Assert.Equal("3", GetAttribute(shell, "Padding"));
        Assert.Equal("5", GetAttribute(innerShell, "Padding"));
    }

    [Fact]
    public void LandscapeCalculatorUsesFullWidthDisplayAboveSingleFunctionRow()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "RowDefinitions", "92,44,*");
        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "WidthRequest", "-1");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HeightRequest", "92");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdContent", "RowDefinitions", "*,1,1.15*");
        AssertVisualStateSetter(document, "LcdLandscape", "ExpressionEntry", "Grid.Row", "0");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdDivider", "Grid.Row", "1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Grid.Row", "2");
        AssertVisualStateSetter(document, "LcdLandscape", "ExpressionEntry", "Entry.FontSize", "22");
        AssertVisualStateSetter(document, "LcdLandscape", "ExpressionEntry", "Entry.Margin", "0,0,56,0");
        AssertVisualStateHasNoSetter(document, "LcdLandscape", "LcdResultLabel", "Label.FontSize");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Label.VerticalTextAlignment", "Center");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "Label.Padding", "8,8,8,8");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdResultLabel", "TranslationY", "0");
        AssertVisualStateSetter(document, "LcdLandscape", "MiniHistoryGrid", "IsVisible", "False");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdStatusStrip", "RowDefinitions", "18");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdStatusStrip", "ColumnDefinitions", "*,Auto,Auto");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdMemoryIndicator", "Grid.Column", "1");
        AssertVisualStateSetter(document, "LcdLandscape", "LcdAngleIndicator", "Grid.Column", "2");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdContent", "RowDefinitions", "58,38,1,*");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Grid.Row", "3");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Label.VerticalTextAlignment", "Center");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "Label.Padding", "8,8,8,8");
        AssertVisualStateSetter(document, "LcdPortrait", "LcdResultLabel", "TranslationY", "0");
        AssertVisualStateSetter(document, "ScientificLandscapeActive", "LandscapeBasicKeypadGrid", "RowSpacing", "6");
        AssertVisualStateSetter(document, "ScientificLandscapeActive", "LandscapeScientificKeypadGrid", "RowSpacing", "6");
        AssertVisualStateSetter(document, "ScientificLandscapeInactive", "LandscapeBasicKeypadGrid", "RowSpacing", "6");
        AssertVisualStateSetter(document, "ScientificLandscapeInactive", "LandscapeScientificKeypadGrid", "RowSpacing", "6");

        var landscapeFunctionPanel = FindNamedElement(document, "LandscapeFunctionPanel");
        var basicFunctionPanel = FindNamedElement(document, "LandscapeBasicFunctionPanel");
        var scientificTopRows = FindNamedElement(document, "LandscapeScientificTopRows");
        Assert.Equal("44", GetAttribute(landscapeFunctionPanel, "RowDefinitions"));
        Assert.Equal("{Binding IsLandscapeBasicMode}", GetAttribute(basicFunctionPanel, "IsVisible"));
        Assert.Equal(9, GetAttribute(basicFunctionPanel, "ColumnDefinitions").Split(',').Length);
        Assert.Equal("*,*", GetAttribute(scientificTopRows, "RowDefinitions"));
        Assert.Equal("6", GetAttribute(scientificTopRows, "RowSpacing"));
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
            Assert.Same(basicFunctionPanel, FindByAutomationId(document, automationId).Parent);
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
    public void CompactLandscapeKeepsSingleCalculatorLayout()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "LandscapeBasicKeypadGrid", "Grid.Column", "0");
        AssertVisualStateSetter(document, "Landscape", "LandscapeScientificKeypadGrid", "Grid.Column", "0");
        AssertVisualStateContainsStateTrigger(document, "CompactLandscape", "{Binding IsCompactLandscape}");
        AssertVisualStateSetter(document, "CompactLandscape", "LargeScreenHost", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "CompactLandscape", "LargeScreenHost", "RowDefinitions", "*");
        AssertVisualStateSetter(document, "CompactLandscape", "LargeScreenSidePanel", "IsVisible", "False");
    }

    [Fact]
    public void FoldPortraitStateKeepsSingleCalculatorOnly()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        var host = FindNamedElement(document, "LargeScreenHost");
        var shell = FindNamedElement(document, "CalculatorShell");
        var sidePanel = FindNamedElement(document, "LargeScreenSidePanel");

        Assert.Equal("Grid", host.Name.LocalName);
        Assert.Equal("Border", shell.Name.LocalName);
        Assert.Equal("Border", sidePanel.Name.LocalName);
        Assert.Equal("*,0", GetAttribute(host, "ColumnDefinitions"));
        Assert.Equal("1", GetAttribute(sidePanel, "Grid.Column"));
        Assert.Equal("False", GetAttribute(sidePanel, "IsVisible"));
        AssertVisualStateContainsStateTrigger(document, "CompactPortrait", "{Binding IsCompactPortrait}");
        AssertVisualStateSetter(document, "CompactPortrait", "LargeScreenHost", "ColumnDefinitions", "*,0");
        AssertVisualStateSetter(document, "CompactPortrait", "LargeScreenHost", "RowDefinitions", "*");
        AssertVisualStateSetter(document, "CompactPortrait", "LargeScreenSidePanel", "IsVisible", "False");
        AssertVisualStateContainsStateTrigger(document, "FoldPortraitSplit", "{Binding IsFoldPortraitSplit}");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenHost", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenHost", "RowDefinitions", "*");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenHost", "ColumnSpacing", "0");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "CalculatorScaleHost", "Grid.Row", "0");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "CalculatorScaleHost", "Grid.Column", "0");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "CalculatorScaleHost", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "CalculatorScaleHost", "VerticalOptions", "Fill");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenSidePanel", "Grid.Row", "0");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenSidePanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenSidePanel", "MaximumWidthRequest", "10000");
        AssertVisualStateSetter(document, "FoldPortraitSplit", "LargeScreenSidePanel", "IsVisible", "False");
    }

    [Fact]
    public void FoldLandscapeStateKeepsSingleCalculatorOnly()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertVisualStateContainsStateTrigger(document, "FoldLandscapeSplit", "{Binding IsFoldLandscapeSplit}");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenHost", "ColumnDefinitions", "*");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenHost", "RowDefinitions", "*");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenHost", "RowSpacing", "0");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "CalculatorScaleHost", "Grid.Row", "0");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "CalculatorScaleHost", "Grid.Column", "0");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "CalculatorScaleHost", "HorizontalOptions", "Fill");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "CalculatorScaleHost", "VerticalOptions", "Fill");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenSidePanel", "Grid.Row", "1");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenSidePanel", "Grid.Column", "0");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenSidePanel", "MaximumWidthRequest", "10000");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenSidePanel", "HeightRequest", "-1");
        AssertVisualStateSetter(document, "FoldLandscapeSplit", "LargeScreenSidePanel", "IsVisible", "False");
    }

    [Fact]
    public void FoldSplitBindingsAreDisabledByViewModelPolicy()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs"));

        Assert.Contains("public bool IsFoldPortraitSplit => false;", source, StringComparison.Ordinal);
        Assert.Contains("public bool IsFoldLandscapeSplit => false;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void MainPageUsesS22UltraBaselineForLayoutWithoutRenderScaleDistortion()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));

        Assert.Contains("S22UltraPortraitWidthDp = 411.0", source, StringComparison.Ordinal);
        Assert.Contains("S22UltraPortraitHeightDp = 882.0", source, StringComparison.Ordinal);
        Assert.Contains("S22UltraLandscapeWidthDp = 882.0", source, StringComparison.Ordinal);
        Assert.Contains("S22UltraLandscapeHeightDp = 411.0", source, StringComparison.Ordinal);
        Assert.Contains("ApplyScaledCalculatorLayout", source, StringComparison.Ordinal);
        Assert.Contains("ApplyIsotropicVisualShape", source, StringComparison.Ordinal);
        Assert.Contains("opticalScale", source, StringComparison.Ordinal);
        Assert.Contains("MinimumKeyHeightDp = 44.0", source, StringComparison.Ordinal);
        Assert.Contains("MinimumLandscapeFunctionHeightDp = 44.0", source, StringComparison.Ordinal);
        Assert.Contains("MinimumLcdResultPaddingDp = 8.0", source, StringComparison.Ordinal);
        Assert.Contains("ApplyMinimumPanelButtonHeight(PortraitMemoryPanel", source, StringComparison.Ordinal);
        Assert.Contains("ApplyMinimumPanelButtonHeight(PortraitScientificPanel", source, StringComparison.Ordinal);
        Assert.Contains("ApplyLandscapeNonEqualButtonHeight", source, StringComparison.Ordinal);
        Assert.Contains("ApplyLcdResultSafeArea", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CalculatorShell.ScaleX", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CalculatorShell.ScaleY", source, StringComparison.Ordinal);
        Assert.Contains("IsLandscapeViewport(width, height, isLargeScreen)", source, StringComparison.Ordinal);
        Assert.Contains("isLargeScreen && width / height < 1.15", source, StringComparison.Ordinal);
        Assert.DoesNotContain("GetS22UltraScaleY", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Math.Clamp(height / baseline", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CalculatorShapeElementsAreNamedForIsotropicRuntimeSizing()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        Assert.Equal("RoundRectangle", FindNamedElement(document, "CalculatorOuterShape").Name.LocalName);
        Assert.Equal("RoundRectangle", FindNamedElement(document, "CalculatorInnerShape").Name.LocalName);
        Assert.Equal("RoundRectangle", FindNamedElement(document, "DisplayFrameShape").Name.LocalName);
        Assert.Equal("RoundRectangle", FindNamedElement(document, "DisplayGlassShape").Name.LocalName);
        Assert.Equal("Border", FindNamedElement(document, "CalculatorInnerShell").Name.LocalName);
        Assert.Equal("Border", FindNamedElement(document, "DisplayGlass").Name.LocalName);
    }

    [Fact]
    public void CalculatorContentCompactRowsUseFixedDpAndFoldOverrideUsesStars()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var calculatorContent = FindNamedElement(document, "CalculatorContent");

        Assert.Equal("188,48,Auto,*", GetAttribute(calculatorContent, "RowDefinitions"));

        AssertVisualStateSetter(document, "Portrait", "CalculatorContent", "RowDefinitions", "208,48,40,Auto,*");
        AssertVisualStateSetter(document, "Landscape", "CalculatorContent", "RowDefinitions", "92,44,*");
        AssertVisualStateSetter(document, "Portrait", "DisplayPanel", "HeightRequest", "208");
        AssertVisualStateSetter(document, "Landscape", "DisplayPanel", "HeightRequest", "92");

        // Fold/large-screen sizing is now driven by code-behind ApplyFoldLayout(width, height),
        // not by VSM. Only verify the Compact baseline + default MaximumHeightRequest clamp here.
        var displayPanel = FindNamedElement(document, "DisplayPanel");
        Assert.Equal("280", GetAttribute(displayPanel, "MaximumHeightRequest"));
    }

    [Fact]
    public void LargeScreenSidePanelShowsHistoryAndMemoWithoutEagerOverlay()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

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
        Assert.Equal("*,*,*,*", GetAttribute(basicKeypad, "RowDefinitions"));
        Assert.Equal("*,*,*,*,*", GetAttribute(scientificKeypad, "RowDefinitions"));
        Assert.Equal(6, GetAttribute(basicKeypad, "ColumnDefinitions").Split(',').Length);
        Assert.Equal("*,*", GetAttribute(scientificTopRows, "RowDefinitions"));
        Assert.Equal("*,*,*", GetAttribute(scientificMainRows, "RowDefinitions"));
        Assert.Equal(9, GetAttribute(scientificTopRows, "ColumnDefinitions").Split(',').Length);
        Assert.Equal(8, GetAttribute(scientificMainRows, "ColumnDefinitions").Split(',').Length);
        Assert.Equal("8", GetAttribute(basicKeypad, "ColumnSpacing"));
        Assert.Equal("6", GetAttribute(basicKeypad, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificKeypad, "ColumnSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "RowSpacing"), GetAttribute(scientificKeypad, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificTopRows, "ColumnSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "RowSpacing"), GetAttribute(scientificTopRows, "RowSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "ColumnSpacing"), GetAttribute(scientificMainRows, "ColumnSpacing"));
        Assert.Equal(GetAttribute(basicKeypad, "RowSpacing"), GetAttribute(scientificMainRows, "RowSpacing"));

        foreach (var element in scientificTopRows.Descendants()
            .Where(element => GetOptionalAttribute(element, "AutomationId")?.EndsWith("_Landscape", StringComparison.Ordinal) == true ||
                GetOptionalAttribute(element, "AutomationId")?.EndsWith("_TopScientificLandscape", StringComparison.Ordinal) == true))
        {
            Assert.InRange(int.Parse(GetAttribute(element, "Grid.Row"), System.Globalization.CultureInfo.InvariantCulture), 0, 1);
            Assert.InRange(int.Parse(GetAttribute(element, "Grid.Column"), System.Globalization.CultureInfo.InvariantCulture), 0, 8);
        }

        foreach (var element in scientificMainRows.Descendants()
            .Where(element => GetOptionalAttribute(element, "AutomationId")?.EndsWith("_Landscape", StringComparison.Ordinal) == true))
        {
            Assert.InRange(int.Parse(GetAttribute(element, "Grid.Row"), System.Globalization.CultureInfo.InvariantCulture), 0, 2);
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
        AssertGridPosition(document, "Key_7_BasicLandscape", "0", "0");
        AssertGridPosition(document, "Key_8_BasicLandscape", "0", "1");
        AssertGridPosition(document, "Key_9_BasicLandscape", "0", "2");
        AssertGridPosition(document, "Key_MAdd_BasicLandscape", "0", "3");
        AssertGridPosition(document, "Key_MR_BasicLandscape", "0", "4");
        AssertGridPosition(document, "Key_Divide_BasicLandscape", "2", "4");
        AssertGridPosition(document, "Key_Multiply_BasicLandscape", "3", "4");
        AssertGridPosition(document, "Key_Equals_BasicLandscape", "2", "5");
        Assert.Equal("2", GetAttribute(FindByAutomationId(document, "Key_Equals_BasicLandscape"), "Grid.RowSpan"));
        Assert.Null(GetOptionalAttribute(FindByAutomationId(document, "Key_Equals_BasicLandscape"), "Grid.ColumnSpan"));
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
        AssertGridPosition(document, "Key_Sin_Landscape", "1", "0");
        AssertGridPosition(document, "Key_Ln_Landscape", "1", "4");
        AssertGridPosition(document, "Key_Square_Landscape", "1", "5");
        AssertGridPosition(document, "Key_Reciprocal_Landscape", "1", "6");
        AssertGridPosition(document, "Key_Factorial_Landscape", "1", "7");
        AssertGridPosition(document, "Key_Second_Landscape", "1", "8");
        AssertGridPosition(document, "Key_7_Landscape", "0", "0");
        AssertGridPosition(document, "Key_Backspace_Landscape", "0", "3");
        AssertGridPosition(document, "Key_Parentheses_Landscape", "0", "4");
        AssertGridPosition(document, "Key_Power_Landscape", "0", "5");
        AssertGridPosition(document, "Key_Sqrt_Landscape", "0", "6");
        AssertGridPosition(document, "Key_Pi_Landscape", "0", "7");
        AssertGridPosition(document, "Key_Clear_Landscape", "1", "7");
        AssertGridPosition(document, "Key_Ans_Landscape", "2", "6");
        AssertGridPosition(document, "Key_Equals_Landscape", "2", "7");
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

        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "CalculatorContent", "RowDefinitions", "208,48,*,6*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "CalculatorContent", "RowSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "Grid.Row", "3");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "RowDefinitions", "*,*,*,*,*,*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "RowSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "KeypadGrid", "ColumnSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", "PortraitMemoryPanel", "ColumnSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "CalculatorContent", "RowDefinitions", "208,48,44,Auto,*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "CalculatorContent", "RowSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "Grid.Row", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "RowDefinitions", "*,*,*,*,*,*");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "RowSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "KeypadGrid", "ColumnSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "PortraitMemoryPanel", "ColumnSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "PortraitScientificPanel", "RowSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", "PortraitScientificPanel", "ColumnSpacing", "4");
        AssertVisualStateSetter(document, "PortraitBasicButtonsLandscapeReset", "CalculatorContent", "RowDefinitions", "92,44,*");

        foreach (var automationId in new[] { "Key_MR", "Key_MAdd", "Key_MSub", "Key_MC" })
        {
            Assert.Equal(automationId, GetAttribute(FindByAutomationId(document, automationId), "Name"));
            AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", automationId, "MinimumHeightRequest", "44");
            AssertVisualStateSetter(document, "PortraitBasicButtonsExpanded", automationId, "HeightRequest", "-1");
            AssertVisualStateSetter(document, "PortraitBasicButtonsScientificReset", automationId, "MinimumHeightRequest", "44");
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

        AssertVisualStateHasNoSetter(document, "PortraitBasicButtonsExpanded", "Key_Equals", "HeightRequest");
        AssertVisualStateHasNoSetter(document, "PortraitBasicButtonsScientificReset", "Key_Equals", "HeightRequest");
    }

    [Fact]
    public void SecondModeButtonsUseReadableLabelAndStateEmphasis()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        AssertSecondModeButton(document, "Key_Second", 16);
        AssertSecondModeButton(document, "Key_Second_Landscape", 15);

        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.Background", "{DynamicResource SecondModeKeyBrush}");
        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.BorderColor", "{DynamicResource ScientificKey}");
        AssertVisualStateSetter(document, "PortraitSecondOff", "Key_Second", "Button.BorderWidth", "1.4");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.Background", "{DynamicResource ClassicToolbarKeyBrush}");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.BorderColor", "{DynamicResource ButtonTextLight}");
        AssertVisualStateSetter(document, "PortraitSecondOn", "Key_Second", "Button.BorderWidth", "2.2");

        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.Background", "{DynamicResource SecondModeKeyBrush}");
        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.BorderColor", "{DynamicResource ScientificKey}");
        AssertVisualStateSetter(document, "LandscapeSecondOff", "Key_Second_Landscape", "Button.BorderWidth", "1.4");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.Background", "{DynamicResource ClassicToolbarKeyBrush}");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.BorderColor", "{DynamicResource ButtonTextLight}");
        AssertVisualStateSetter(document, "LandscapeSecondOn", "Key_Second_Landscape", "Button.BorderWidth", "2.2");
    }

    [Fact]
    public void CalculatorButtonFontAuditExcludesLcdAndKeepsSmallLabelsReadable()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var auditedButtons = new (string AutomationId, double MinimumFontSize)[]
        {
            ("Toolbar_Sci", 15),
            ("Toolbar_Memo", 15),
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
        Assert.True(
            GetDoubleAttribute(button, "FontSize") >= minimumFontSize,
            $"{automationId} should use FontSize >= {minimumFontSize}.");
    }

    private static void AssertFlexibleScientificLandscapeButton(XDocument document, string automationId)
    {
        var button = FindByAutomationId(document, automationId);

        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal(44, GetDoubleAttribute(button, "MinimumHeightRequest"));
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
