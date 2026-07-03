using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;
using System.Globalization;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class ToolViewModelTests
{
    [Fact]
    public void Settings_LoadsAvailableThemesAndCurrentSelection()
    {
        var vm = CreateSettingsViewModel();

        Assert.Single(vm.ThemeOptions);
        Assert.Equal(CalculatorTheme.ClassicGreen, vm.SelectedTheme!.Theme);
        Assert.DoesNotContain(vm.ThemeOptions, option => option.Theme.ToString() is "SolarLight" or "Sepia");
        Assert.DoesNotContain(vm.ThemeOptions, option => option.Theme != CalculatorTheme.ClassicGreen);
        Assert.Equal(0, vm.HapticIntensityLevel);
        Assert.Equal(0, vm.SoundVolumeLevel);
        Assert.False(vm.IsPro);
        Assert.Contains("1.2", vm.VersionText);
    }

    [Fact]
    public void Settings_ThemeOptionsExposeOnlyClassicGreenForOneZero()
    {
        var themeService = new FakeThemeService();
        var vm = CreateSettingsViewModel(themeService);

        Assert.Single(vm.ThemeOptions);
        Assert.Equal(CalculatorTheme.ClassicGreen, vm.ThemeOptions[0].Theme);
        Assert.Equal(CalculatorTheme.ClassicGreen, themeService.CurrentTheme);
    }

    [Fact]
    public void Settings_HapticsStayDisabledForFreeEdition()
    {
        var haptics = new FakeHapticSettings();
        var vm = CreateSettingsViewModel(haptics: haptics);

        vm.HapticIntensityLevel = 7;

        Assert.False(haptics.IsEnabled);
        Assert.Equal(0, haptics.IntensityLevel);
        Assert.False(haptics.WasTapped);
    }

    [Fact]
    public void Settings_HapticZeroDisablesFeedback()
    {
        var haptics = new FakeHapticSettings { IntensityLevel = 8 };
        var vm = CreateSettingsViewModel(haptics: haptics);

        vm.HapticIntensityLevel = 0;

        Assert.False(haptics.IsEnabled);
        Assert.Equal(0, haptics.IntensityLevel);
    }

    [Fact]
    public void Settings_SoundStaysDisabledForOneZeroFree()
    {
        var sound = new FakeSoundSettings();
        var vm = CreateSettingsViewModel(sound: sound);

        vm.SoundVolumeLevel = 6;

        Assert.False(sound.IsEnabled);
        Assert.Equal(0, sound.VolumeLevel);
        Assert.False(sound.WasClicked);
    }

    [Fact]
    public async Task Settings_OpenUnitsNavigates()
    {
        var navigation = new FakeNavigationService();
        var vm = CreateSettingsViewModel(navigation: navigation);

        await vm.OpenUnitsCommand.ExecuteAsync(null);

        Assert.Equal("units", navigation.LastRoute);
    }

    [Fact]
    public async Task Settings_OpenCurrencyNavigates()
    {
        var navigation = new FakeNavigationService();
        var vm = CreateSettingsViewModel(navigation: navigation);

        await vm.OpenCurrencyCommand.ExecuteAsync(null);

        Assert.Equal("currency", navigation.LastRoute);
    }

    [Fact]
    public async Task Settings_ProRoadmapShowsDialog()
    {
        var dialog = new FakeSettingsDialog();
        var vm = CreateSettingsViewModel(dialog: dialog);

        await vm.ShowProRoadmapCommand.ExecuteAsync(null);

        Assert.True(dialog.WasShown);
    }

    [Fact]
    public async Task Settings_OpenPrivacyPolicyUsesPublishedPolicyUrl()
    {
        var launcher = new FakeExternalLauncher();
        var vm = CreateSettingsViewModel(launcher: launcher);

        await vm.OpenPrivacyPolicyCommand.ExecuteAsync(null);

        Assert.Equal(
            "https://xeous01.github.io/retro-scientific-calculator/privacy-policy.html",
            launcher.LastUri);
    }

    [Fact]
    public void UnitConverter_InitializesUnitsForDefaultCategory()
    {
        var vm = new UnitConverterViewModel();

        Assert.NotEmpty(vm.CategoryOptions);
        Assert.NotEmpty(vm.UnitOptions);
        Assert.Equal("1", vm.ValueText);
    }

    [Fact]
    public void UnitConverter_ConvertsLength()
    {
        var vm = new UnitConverterViewModel { ValueText = "1000" };
        vm.SelectedCategoryOption = vm.CategoryOptions.Single(option => option.Category == UnitCategory.Length);
        vm.FromUnit = "m";
        vm.ToUnit = "km";

        vm.ConvertCommand.Execute(null);

        Assert.Equal("1 km", vm.ResultText);
    }

    [Fact]
    public void UnitConverter_InvalidInputSetsError()
    {
        var vm = new UnitConverterViewModel { ValueText = "abc" };

        vm.ConvertCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public void UnitConverter_ChangingCategoryRefreshesUnits()
    {
        var vm = new UnitConverterViewModel();

        vm.SelectedCategoryOption = vm.CategoryOptions.Single(option => option.Category == UnitCategory.Temperature);

        Assert.Contains(vm.UnitOptions, unit => unit.Code == "C");
    }

    [Fact]
    public void UnitConverter_SameUnitReturnsInput()
    {
        var vm = new UnitConverterViewModel { ValueText = "42", FromUnit = "m", ToUnit = "m" };

        vm.ConvertCommand.Execute(null);

        Assert.Equal("42 m", vm.ResultText);
    }

    [Fact]
    public void UnitConverter_LoadsLocalizedLabels()
    {
        var vm = new UnitConverterViewModel(null, key => key == "Unit_Length_Meter" ? "미터 (m)" : key);

        Assert.Contains(vm.UnitOptions, unit => unit.Label == "미터 (m)");
    }

    [Fact]
    public void UnitConverter_PinCurrentPairPersistsFavorite()
    {
        var store = new FakeUnitConversionStore();
        var vm = new UnitConverterViewModel(store);

        vm.FromUnit = "m";
        vm.ToUnit = "ft";
        vm.PinCurrentPairCommand.Execute(null);

        Assert.Single(vm.FavoritePairs);
        Assert.Contains(store.Favorites, pair => pair.FromUnit == "m" && pair.ToUnit == "ft");
    }

    [Fact]
    public void UnitConverter_DeleteFavoriteRemovesAndPersistsFavorite()
    {
        var store = new FakeUnitConversionStore();
        var vm = new UnitConverterViewModel(store);
        vm.FromUnit = "m";
        vm.ToUnit = "ft";
        vm.PinCurrentPairCommand.Execute(null);
        var favorite = Assert.Single(vm.FavoritePairs);

        vm.DeleteFavoriteCommand.Execute(favorite);

        Assert.Empty(vm.FavoritePairs);
        Assert.Empty(store.Favorites);
    }

    [Fact]
    public void UnitConverter_UseFavoriteAppliesPairAndKeepsCurrentInput()
    {
        var store = new FakeUnitConversionStore();
        store.SaveFavorites([new UnitPair(UnitCategory.Length, "m", "ft")]);
        var vm = new UnitConverterViewModel(store)
        {
            ValueText = "12",
            FromUnit = "km",
            ToUnit = "mi"
        };

        vm.UsePairCommand.Execute(vm.FavoritePairs[0]);

        Assert.Equal("12", vm.ValueText);
        Assert.Equal("m", vm.FromUnit);
        Assert.Equal("ft", vm.ToUnit);
        Assert.Equal("39.37007874 ft", vm.ResultText);
    }

    [Fact]
    public void UnitConverter_RestoresLastPairForCategory()
    {
        var store = new FakeUnitConversionStore();
        store.SaveLastPair(new UnitPair(UnitCategory.Length, "km", "mi"));

        var vm = new UnitConverterViewModel(store);

        Assert.Equal("km", vm.FromUnit);
        Assert.Equal("mi", vm.ToUnit);
    }

    [Fact]
    public void UnitConverter_RecentConversionsAreCappedAtFive()
    {
        var store = new FakeUnitConversionStore();
        var vm = new UnitConverterViewModel(store);

        foreach (var pair in new[] { ("m", "cm"), ("m", "mm"), ("m", "km"), ("m", "in"), ("m", "ft"), ("m", "yd") })
        {
            vm.FromUnit = pair.Item1;
            vm.ToUnit = pair.Item2;
            vm.ConvertCommand.Execute(null);
        }

        Assert.Equal(5, vm.RecentConversions.Count);
        Assert.Equal(5, store.Recent.Count);
    }

    [Fact]
    public void UnitConverter_RecentConversionsPersistEachOriginalValueAndResult()
    {
        var store = new FakeUnitConversionStore();
        var vm = new UnitConverterViewModel(store);

        vm.ValueText = "1";
        vm.FromUnit = "m";
        vm.ToUnit = "cm";
        vm.ConvertCommand.Execute(null);

        vm.ValueText = "2";
        vm.FromUnit = "m";
        vm.ToUnit = "mm";
        vm.ConvertCommand.Execute(null);

        var centimeterRecord = store.Recent.Single(record => record.ToUnit == "cm");
        Assert.Equal("1", centimeterRecord.Value);
        Assert.Equal("100", centimeterRecord.Result);
        Assert.Equal("1 m = 100 cm", vm.RecentConversions.Single(item => item.ToUnit == "cm").Label);
    }

    [Fact]
    public void UnitConverter_UseRecentRestoresPairAndValue()
    {
        var store = new FakeUnitConversionStore();
        store.SaveRecent([new UnitConversionRecord(UnitCategory.Length, "m", "cm", "3", "300")]);
        var vm = new UnitConverterViewModel(store)
        {
            ValueText = "7",
            FromUnit = "km",
            ToUnit = "mi"
        };

        vm.UsePairCommand.Execute(vm.RecentConversions[0]);

        Assert.Equal("3", vm.ValueText);
        Assert.Equal("m", vm.FromUnit);
        Assert.Equal("cm", vm.ToUnit);
        Assert.Equal("300 cm", vm.ResultText);
    }

    [Fact]
    public void UnitConverter_FavoriteLabelUsesReadableArrowAndBothUnits()
    {
        var vm = new UnitConverterViewModel();

        vm.FromUnit = "m";
        vm.ToUnit = "cm";
        vm.PinCurrentPairCommand.Execute(null);

        var favorite = Assert.Single(vm.FavoritePairs);
        Assert.Equal("Unit_Length_Meter → Unit_Length_Centimeter", favorite.Label);
    }

    [Fact]
    public async Task UnitConverter_ConvertsAfterInputDebounce()
    {
        var vm = new UnitConverterViewModel();
        vm.FromUnit = "m";
        vm.ToUnit = "cm";

        vm.ValueText = "2";
        await Task.Delay(150);

        Assert.Equal("200 cm", vm.ResultText);
    }

    [Fact]
    public async Task CurrencyConverter_ConvertsWithFetchedRate()
    {
        var rateService = new FakeCurrencyRateService(new CurrencyRateSnapshot("USD", "KRW", 1380m, new DateTimeOffset(2026, 5, 18, 12, 0, 0, TimeSpan.Zero)));
        var store = new FakeCurrencyConversionStore();
        var vm = new CurrencyConverterViewModel(rateService, store, CurrencyLocalize)
        {
            AmountText = "100",
            FromCurrency = "USD",
            ToCurrency = "KRW"
        };

        await vm.ConvertCommand.ExecuteAsync(null);

        Assert.Equal("138000 KRW", vm.ResultText);
        Assert.Contains("1 USD = 1380 KRW", vm.RateInfoText);
        Assert.Single(vm.RecentConversions);
        Assert.NotNull(store.LoadCachedRate("USD", "KRW"));
    }

    [Fact]
    public async Task CurrencyConverter_UsesCachedRateWhenNetworkFails()
    {
        var store = new FakeCurrencyConversionStore();
        store.SaveCachedRate(new CurrencyRateSnapshot("USD", "KRW", 1300m, new DateTimeOffset(2026, 5, 17, 12, 0, 0, TimeSpan.Zero)));
        var vm = new CurrencyConverterViewModel(new FakeCurrencyRateService(null, shouldFail: true), store, CurrencyLocalize)
        {
            AmountText = "2",
            FromCurrency = "USD",
            ToCurrency = "KRW"
        };

        await vm.ConvertCommand.ExecuteAsync(null);

        Assert.Equal("2600 KRW", vm.ResultText);
        Assert.Contains("cached", vm.RateInfoText, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, vm.ErrorText);
    }

    [Fact]
    public async Task CurrencyConverter_ShowsErrorWhenNoRateOrCache()
    {
        var vm = new CurrencyConverterViewModel(new FakeCurrencyRateService(null, shouldFail: true), new FakeCurrencyConversionStore(), CurrencyLocalize);

        await vm.ConvertCommand.ExecuteAsync(null);

        Assert.Equal("Rate unavailable", vm.ErrorText);
    }

    [Fact]
    public void CurrencyConverter_FavoritesCanBeAddedUsedAndDeleted()
    {
        var store = new FakeCurrencyConversionStore();
        var vm = new CurrencyConverterViewModel(new FakeCurrencyRateService(null), store, CurrencyLocalize)
        {
            AmountText = "7",
            FromCurrency = "USD",
            ToCurrency = "KRW"
        };

        vm.AddFavoriteCommand.Execute(null);
        var favorite = Assert.Single(vm.FavoritePairs);
        vm.FromCurrency = "EUR";
        vm.ToCurrency = "JPY";
        vm.UsePairCommand.Execute(favorite);

        Assert.Equal("7", vm.AmountText);
        Assert.Equal("USD", vm.FromCurrency);
        Assert.Equal("KRW", vm.ToCurrency);

        vm.DeleteFavoriteCommand.Execute(favorite);
        Assert.Empty(vm.FavoritePairs);
        Assert.Empty(store.Favorites);
    }

    [Fact]
    public void CurrencyConverter_RecentTapRestoresPairAndAmount()
    {
        var store = new FakeCurrencyConversionStore();
        store.SaveRecent([new CurrencyConversionRecord("USD", "KRW", "25", "34500", 1380m, DateTimeOffset.Now)]);
        var vm = new CurrencyConverterViewModel(new FakeCurrencyRateService(null), store, CurrencyLocalize)
        {
            AmountText = "1",
            FromCurrency = "EUR",
            ToCurrency = "JPY"
        };

        vm.UsePairCommand.Execute(vm.RecentConversions[0]);

        Assert.Equal("25", vm.AmountText);
        Assert.Equal("USD", vm.FromCurrency);
        Assert.Equal("KRW", vm.ToCurrency);
    }

    [Fact]
    public void Statistics_CalculatesDefaultDataset()
    {
        var vm = new StatisticsViewModel();

        vm.CalculateCommand.Execute(null);

        Assert.Equal(18, vm.Results.Count);
        Assert.Equal(6, vm.PrimaryResults.Count);
        Assert.Equal(12, vm.DetailResults.Count);
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Mean" && row.Value == "3");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Q1" && row.Value == "2");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_StandardError");
    }

    [Fact]
    public void Statistics_ParsesLineBreaksAndSpaces()
    {
        var vm = new StatisticsViewModel { ValuesText = "1 2\r\n3" };

        vm.CalculateCommand.Execute(null);

        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Count" && row.Value == "3");
    }

    [Fact]
    public void Statistics_InvalidNumberSetsError()
    {
        var vm = new StatisticsViewModel { ValuesText = "1, nope" };

        vm.CalculateCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public void Statistics_EmptyInputSetsError()
    {
        var vm = new StatisticsViewModel { ValuesText = "" };

        vm.CalculateCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public void Statistics_ResultCanBeClearedByRecalculation()
    {
        var vm = new StatisticsViewModel { ValuesText = "bad" };
        vm.CalculateCommand.Execute(null);

        vm.ValuesText = "2, 4";
        vm.CalculateCommand.Execute(null);

        Assert.Equal(string.Empty, vm.ErrorText);
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Mean" && row.Value == "3");
    }

    [Fact]
    public void Statistics_TwoVariableCalculatesPairedSummary()
    {
        var vm = new StatisticsViewModel { PairsText = "1,2\n2,4\n3,6" };

        vm.ShowTwoVariableCommand.Execute(null);

        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_MeanX" && row.Value == "2");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_MeanY" && row.Value == "4");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_SumXY" && row.Value == "28");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_PearsonR" && row.Value == "1");
    }

    [Fact]
    public void Statistics_RegressionCalculatesEquation()
    {
        var vm = new StatisticsViewModel { PairsText = "1,2\n2,4\n3,6" };

        vm.ShowRegressionCommand.Execute(null);

        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_RegressionEquation" && row.Value == "y = 2x + 0");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Slope" && row.Value == "2");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_RSquared" && row.Value == "1");
    }

    [Fact]
    public void Statistics_RegressionConstantYShowsUnavailableCorrelation()
    {
        var vm = new StatisticsViewModel { PairsText = "1,5\n2,5\n3,5" };

        vm.ShowRegressionCommand.Execute(null);

        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_RegressionEquation" && row.Value == "y = 5");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_PearsonR" && row.Value == "Stats_NotAvailable");
    }

    [Fact]
    public void Statistics_InvalidPairSetsError()
    {
        var vm = new StatisticsViewModel { PairsText = "1,2,3" };

        vm.ShowTwoVariableCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public async Task Statistics_CopyResultsUsesClipboard()
    {
        var clipboard = new FakeClipboardService();
        var vm = new StatisticsViewModel(key => key, clipboard);
        vm.CalculateCommand.Execute(null);

        await vm.CopyResultsCommand.ExecuteAsync(null);

        Assert.Contains("Stats_Mean", clipboard.Text);
    }

    [Fact]
    public void Graph_DefaultFunctionGeneratesPoints()
    {
        var vm = new GraphViewModel();

        vm.PlotCommand.Execute(null);

        Assert.NotEmpty(vm.Points);
        Assert.NotEmpty(vm.Series);
        Assert.Equal(string.Empty, vm.ErrorText);
    }

    [Fact]
    public void Graph_PlotCreatesTraceAtViewportCenter()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";

        vm.PlotCommand.Execute(null);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal("x", vm.TraceExpression);
        Assert.Equal("0", vm.TraceXText);
        Assert.Contains("x=0", vm.TraceText);
        Assert.Contains("y=0", vm.TraceText);
    }

    [Fact]
    public void Graph_InvalidRangeSetsError()
    {
        var vm = new GraphViewModel { XMinText = "5", XMaxText = "1" };

        vm.PlotCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public void Graph_InvalidStepSetsError()
    {
        var vm = new GraphViewModel { StepText = "0" };

        vm.PlotCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
    }

    [Fact]
    public void Graph_ParsesLinearExpression()
    {
        var vm = new GraphViewModel { XMinText = "0", XMaxText = "1", StepText = "1" };
        vm.Functions[0].Expression = "2*x+1";

        vm.PlotCommand.Execute(null);

        Assert.Contains(vm.Points, point => point.X == 1 && point.Y == 3);
    }

    [Fact]
    public void Graph_ExpressionChangeAutomaticallyReplots()
    {
        var vm = new GraphViewModel { XMinText = "0", XMaxText = "1", StepText = "1" };

        vm.Functions[0].Expression = "2*x+1";

        Assert.Contains(vm.Points, point => point.X == 1 && point.Y == 3);
    }

    [Fact]
    public void Graph_RangeChangeAutomaticallyReplots()
    {
        var vm = new GraphViewModel { StepText = "1" };

        vm.XMinText = "0";
        vm.XMaxText = "1";

        Assert.Equal(0m, vm.Viewport.XMin);
        Assert.Equal(1m, vm.Viewport.XMax);
        Assert.NotEmpty(vm.Series);
    }

    [Fact]
    public void Graph_SinExpressionGeneratesSeries()
    {
        var vm = new GraphViewModel();

        vm.PlotCommand.Execute(null);

        Assert.Empty(vm.ErrorText);
        Assert.NotEmpty(vm.Series[0].Samples);
    }

    [Fact]
    public void Graph_ExpressionPadInsertsTokenAtActiveCursor()
    {
        var vm = new GraphViewModel();
        vm.Functions[0].Expression = "sinx";
        vm.FocusGraphExpression(vm.Functions[0]);
        vm.Functions[0].CursorPosition = 3;

        vm.InsertGraphExpressionTokenCommand.Execute("(");
        vm.InsertGraphExpressionTokenCommand.Execute(")");

        Assert.Equal("sin()x", vm.Functions[0].Expression);
        Assert.Equal(5, vm.Functions[0].CursorPosition);
        Assert.True(vm.IsGraphExpressionPadVisible);
    }

    [Fact]
    public void Graph_ExpressionPadBackspaceDeletesSelectionOrPreviousCharacter()
    {
        var vm = new GraphViewModel();
        vm.Functions[0].Expression = "sin(x)";
        vm.FocusGraphExpression(vm.Functions[0]);
        vm.Functions[0].CursorPosition = 3;
        vm.Functions[0].SelectionLength = 3;

        vm.GraphExpressionBackspaceCommand.Execute(null);

        Assert.Equal("sin", vm.Functions[0].Expression);
        Assert.Equal(3, vm.Functions[0].CursorPosition);

        vm.GraphExpressionBackspaceCommand.Execute(null);

        Assert.Equal("si", vm.Functions[0].Expression);
        Assert.Equal(2, vm.Functions[0].CursorPosition);
    }

    [Fact]
    public void Graph_ExpressionPadClearEmptiesActiveExpression()
    {
        var vm = new GraphViewModel();
        vm.Functions[0].Expression = "x^2";
        vm.FocusGraphExpression(vm.Functions[0]);

        vm.ClearGraphExpressionCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Functions[0].Expression);
        Assert.Equal(0, vm.Functions[0].CursorPosition);
        Assert.Equal(0, vm.Functions[0].SelectionLength);
    }

    [Fact]
    public void Graph_ExpressionPadDoneHidesPadAndPlotsCurrentExpression()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.FocusGraphExpression(vm.Functions[0]);

        vm.DoneGraphExpressionCommand.Execute(null);

        Assert.False(vm.IsGraphExpressionPadVisible);
        Assert.Equal("x", vm.TraceExpression);
        Assert.Contains("y=0", vm.TraceText);
        Assert.NotEmpty(vm.Series);
    }

    [Fact]
    public void Graph_SelectTraceSeriesUsesCurrentTraceX()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.Functions[1].Expression = "x-2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);
        vm.TraceXText = "5";
        vm.ApplyTraceXCommand.Execute(null);

        vm.SelectTraceSeriesCommand.Execute(1);

        Assert.Equal(1, vm.ActiveTraceSeriesIndex);
        Assert.Equal("x-2", vm.TraceExpression);
        Assert.Equal("5", vm.TraceXText);
        Assert.Contains("x=5", vm.TraceText);
        Assert.Contains("y=3", vm.TraceText);
    }

    [Fact]
    public void Graph_SelectingSameTraceSeriesTogglesBubbleOffAndOn()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);

        vm.SelectTraceSeriesCommand.Execute(0);

        Assert.False(vm.IsTraceOverlayEnabled);
        Assert.True(vm.IsTraceVisible);
        Assert.Contains("x=0", vm.TraceText);
        Assert.Equal(1, vm.Trace1ButtonOpacity, precision: 2);
        Assert.Equal("Transparent", vm.Trace1ButtonBackgroundColor);
        Assert.Equal(vm.Functions[0].Color, vm.Trace1ButtonTextColor);

        vm.SelectTraceSeriesCommand.Execute(0);

        Assert.True(vm.IsTraceOverlayEnabled);
        Assert.True(vm.IsTraceVisible);
        Assert.Equal(1, vm.Trace1ButtonOpacity, precision: 2);
        Assert.Equal(vm.Functions[0].Color, vm.Trace1ButtonBackgroundColor);
        Assert.Equal("#FFFFFF", vm.Trace1ButtonTextColor);
    }

    [Fact]
    public void Graph_SelectingVisibleTraceSeriesTogglesBubbleOnFirstTapAfterPlot()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);

        vm.SelectTraceSeriesCommand.Execute(0);

        Assert.False(vm.IsTraceOverlayEnabled);
        Assert.True(vm.IsTraceVisible);
        Assert.Equal(0, vm.ActiveTraceSeriesIndex);
        Assert.Equal("Transparent", vm.Trace1ButtonBackgroundColor);
    }

    [Fact]
    public void Graph_SelectingDifferentTraceSeriesShowsBubble()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.Functions[1].Expression = "x+2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);
        vm.SelectTraceSeriesCommand.Execute(0);
        vm.SelectTraceSeriesCommand.Execute(0);

        vm.SelectTraceSeriesCommand.Execute(1);

        Assert.True(vm.IsTraceOverlayEnabled);
        Assert.Equal(1, vm.ActiveTraceSeriesIndex);
        Assert.Equal(1, vm.Trace2ButtonOpacity, precision: 2);
        Assert.Equal(vm.Functions[1].Color, vm.Trace2ButtonBackgroundColor);
        Assert.Equal("#FFFFFF", vm.Trace2ButtonTextColor);
        Assert.Contains("x+2", vm.TraceText);
    }

    [Fact]
    public void Graph_SelectingDifferentTraceSeriesRepositionsBubbleInsideViewport()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "0*x";
        vm.Functions[1].Expression = "x*x";
        vm.Functions[1].IsEnabled = true;
        vm.XMinText = "0";
        vm.XMaxText = "10";
        vm.YMinText = "0";
        vm.YMaxText = "10";
        vm.StepText = "0.1";
        vm.TraceXText = "9";
        vm.ApplyTraceXCommand.Execute(null);

        vm.SelectTraceSeriesCommand.Execute(1);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal(1, vm.ActiveTraceSeriesIndex);
        Assert.True(decimal.Parse(vm.TraceXText, CultureInfo.InvariantCulture) <= 4m);
        Assert.InRange(vm.TraceScreenX, 0, 1000);
        Assert.InRange(vm.TraceScreenY, 0, 600);
    }

    [Fact]
    public void Graph_DisabledTraceSeriesButtonIsVeryDim()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);

        Assert.Equal(0.28, vm.Trace2ButtonOpacity, precision: 2);
        Assert.Equal(0.28, vm.Trace3ButtonOpacity, precision: 2);
        Assert.Equal(0.28, vm.Trace4ButtonOpacity, precision: 2);
    }

    [Fact]
    public void Graph_EnabledUnselectedTraceSeriesIsClearButNotFilled()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.Functions[1].Expression = "x+2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);

        Assert.Equal(1, vm.Trace2ButtonOpacity, precision: 2);
        Assert.Equal("Transparent", vm.Trace2ButtonBackgroundColor);
        Assert.Equal(vm.Functions[1].Color, vm.Trace2ButtonTextColor);
    }

    [Fact]
    public void Graph_SelectTraceSeriesUsesFunctionSlotWhenEarlierFunctionDisabled()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].IsEnabled = false;
        vm.Functions[1].Expression = "x+2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);

        vm.SelectTraceSeriesCommand.Execute(1);

        Assert.Equal(1, vm.ActiveTraceSeriesIndex);
        Assert.Equal("x+2", vm.TraceExpression);
        Assert.Contains("x=0", vm.TraceText);
        Assert.Contains("y=2", vm.TraceText);
    }

    [Fact]
    public void Graph_TraceStepCommandsMoveByCurrentStep()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.StepText = "0.5";
        vm.PlotCommand.Execute(null);

        vm.StepTraceRightCommand.Execute(null);
        vm.StepTraceRightCommand.Execute(null);
        vm.StepTraceLeftCommand.Execute(null);

        Assert.Equal("0.5", vm.TraceXText);
        Assert.Contains("x=0.5", vm.TraceText);
        Assert.Contains("y=0.5", vm.TraceText);
    }

    [Fact]
    public void Graph_AngleModeToggleReplotsTrigFunctions()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "sin(x)";

        vm.ToggleAngleModeCommand.Execute(null);
        vm.TraceXText = "90";
        vm.ApplyTraceXCommand.Execute(null);

        Assert.Equal(AngleMode.Degrees, vm.AngleMode);
        Assert.Equal("TRIG DEG", vm.AngleModeText);
        Assert.Contains("y=1", vm.TraceText);
    }

    [Fact]
    public void Graph_AngleModeToggleKeepsViewportAndSeriesShape()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "sin(x)";
        var before = vm.Series[0].Samples.Select(sample => sample.Y).ToArray();
        var beforeViewport = vm.Viewport;

        vm.ToggleAngleModeCommand.Execute(null);

        Assert.Equal(beforeViewport.XMin, vm.Viewport.XMin);
        Assert.Equal(beforeViewport.XMax, vm.Viewport.XMax);
        Assert.Equal(before, vm.Series[0].Samples.Select(sample => sample.Y).ToArray());
    }

    [Fact]
    public void Graph_SelectZoomAxisUpdatesMode()
    {
        var vm = new GraphViewModel();

        vm.SelectZoomAxisCommand.Execute("X");

        Assert.Equal(GraphZoomAxisMode.X, vm.ZoomAxisMode);
        Assert.Equal("#4F7FD8", vm.ZoomXButtonBackgroundColor);
        Assert.Equal("Transparent", vm.ZoomYButtonBackgroundColor);
    }

    [Fact]
    public void Graph_ZoomFromViewportCanZoomXOnly()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);

        vm.ZoomAtFromViewport(vm.Viewport, 500, 300, 2, 1);

        Assert.Equal("-5", vm.XMinText);
        Assert.Equal("5", vm.XMaxText);
        Assert.Equal("-5", vm.YMinText);
        Assert.Equal("5", vm.YMaxText);
    }

    [Fact]
    public void Graph_ZoomFromViewportCanZoomYOnly()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);

        vm.ZoomAtFromViewport(vm.Viewport, 500, 300, 1, 2);

        Assert.Equal("-10", vm.XMinText);
        Assert.Equal("10", vm.XMaxText);
        Assert.Equal("-2.5", vm.YMinText);
        Assert.Equal("2.5", vm.YMaxText);
    }

    [Fact]
    public void Graph_SetTraceXToPiUpdatesTraceInput()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "sin(x)";

        vm.SetTraceXToPiCommand.Execute(null);

        Assert.Equal(Math.PI.ToString("G6", CultureInfo.InvariantCulture), vm.TraceXText);
        Assert.Contains("x=3.14159", vm.TraceText);
    }

    [Fact]
    public void Graph_ApplyTraceXOutsideViewportKeepsLabelAndHidesCanvasBubble()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);

        vm.TraceXText = "20";
        vm.ApplyTraceXCommand.Execute(null);

        Assert.False(vm.IsTraceVisible);
        Assert.Equal("20", vm.TraceXText);
        Assert.Contains("x=20", vm.TraceText);
        Assert.Contains("y=20", vm.TraceText);
    }

    [Fact]
    public void Graph_TraceStaysOnSameWorldPointAfterPan()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);
        vm.TraceXText = "0";
        vm.ApplyTraceXCommand.Execute(null);
        var originalScreenX = vm.TraceScreenX;

        vm.Pan(100, 0);

        Assert.True(vm.IsTraceVisible);
        Assert.Contains("x=0", vm.TraceText);
        Assert.NotEqual(originalScreenX, vm.TraceScreenX);
    }

    [Fact]
    public void Graph_PanReanchorsTraceToViewportCenterWhenTraceLeavesScreen()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "0*x";
        vm.PlotCommand.Execute(null);
        vm.TraceXText = "9";
        vm.ApplyTraceXCommand.Execute(null);

        vm.Pan(900, 0);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal("-18", vm.TraceXText);
        Assert.Contains("x=-18", vm.TraceText);
        Assert.Contains("y=0", vm.TraceText);
    }

    [Fact]
    public void Graph_ZoomReanchorsTraceToViewportCenterWhenTraceLeavesScreen()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "0*x";
        vm.PlotCommand.Execute(null);
        vm.TraceXText = "9";
        vm.ApplyTraceXCommand.Execute(null);

        vm.ZoomAtFromViewport(vm.Viewport, 500, 300, 4);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal("0", vm.TraceXText);
        Assert.Contains("x=0", vm.TraceText);
        Assert.Contains("y=0", vm.TraceText);
    }

    [Fact]
    public void Graph_TraceXStaysFixedAndBubbleRepositionsAfterZoom()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.PlotCommand.Execute(null);
        vm.TraceXText = "1";
        vm.ApplyTraceXCommand.Execute(null);
        var originalScreenX = vm.TraceScreenX;

        vm.ZoomAtFromViewport(vm.Viewport, 500, 300, 2);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal("1", vm.TraceXText);
        Assert.Contains("x=1", vm.TraceText);
        Assert.NotEqual(originalScreenX, vm.TraceScreenX);
    }

    [Fact]
    public void Graph_ResizeRecomputesTraceScreenPosition()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "0*x";
        vm.PlotCommand.Execute(null);

        vm.Resize(320, 180);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal("0", vm.TraceXText);
        Assert.Equal(160, vm.TraceScreenX, precision: 6);
        Assert.Equal(90, vm.TraceScreenY, precision: 6);
    }

    [Fact]
    public void Graph_ZoomAtUsesTouchedWorldPointAndUpdatesRangeText()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);

        vm.ZoomAt(750, 300, 2);

        Assert.Equal("0", vm.XMinText);
        Assert.Equal("10", vm.XMaxText);
        Assert.Equal("-2.5", vm.YMinText);
        Assert.Equal("2.5", vm.YMaxText);
    }

    [Fact]
    public void Graph_ZoomFromViewportUsesStablePinchStart()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        var sourceViewport = vm.Viewport;

        vm.ZoomAtFromViewport(sourceViewport, 500, 300, 2);
        vm.ZoomAtFromViewport(sourceViewport, 500, 300, 4);

        Assert.Equal("-2.5", vm.XMinText);
        Assert.Equal("2.5", vm.XMaxText);
        Assert.Equal("-1.25", vm.YMinText);
        Assert.Equal("1.25", vm.YMaxText);
    }

    [Fact]
    public void Graph_ResetViewportRestoresDefaultRange()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.ZoomAt(750, 300, 2);

        vm.ResetViewportCommand.Execute(null);

        Assert.Equal("-10", vm.XMinText);
        Assert.Equal("10", vm.XMaxText);
        Assert.Equal("-5", vm.YMinText);
        Assert.Equal("5", vm.YMaxText);
    }

    [Fact]
    public async Task Graph_SharePngUsesExportService()
    {
        var export = new FakeGraphExportService();
        var vm = new GraphViewModel(new Calculator.Core.GraphSeriesGenerator(), export, key => key);

        await vm.SharePngCommand.ExecuteAsync(null);

        Assert.True(export.WasCalled);
    }

    private static SettingsViewModel CreateSettingsViewModel(
        FakeThemeService? themeService = null,
        FakeHapticSettings? haptics = null,
        FakeSoundSettings? sound = null,
        FakeNavigationService? navigation = null,
        FakeSettingsDialog? dialog = null,
        FakeExternalLauncher? launcher = null)
    {
        return new SettingsViewModel(
            themeService ?? new FakeThemeService(),
            haptics ?? new FakeHapticSettings(),
            sound ?? new FakeSoundSettings(),
            navigation ?? new FakeNavigationService(),
            dialog ?? new FakeSettingsDialog(),
            launcher ?? new FakeExternalLauncher(),
            new FakeAppInfo(),
            key => key);
    }

    private sealed class FakeThemeService : IThemeService
    {
        public CalculatorTheme CurrentTheme { get; private set; } = CalculatorTheme.ClassicGreen;

        public IReadOnlyList<CalculatorTheme> Themes { get; } =
            [
                CalculatorTheme.ClassicGreen
            ];

        public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        public void ApplyTheme(CalculatorTheme theme)
        {
            CurrentTheme = theme;
            ThemeChanged?.Invoke(this, new ThemeChangedEventArgs(theme));
        }
    }

    private sealed class FakeHapticSettings : IHapticSettings
    {
        private int intensityLevel;

        public bool IsEnabled
        {
            get => AppEdition.IsPro && IntensityLevel > 0;
            set => IntensityLevel = AppEdition.IsPro && value ? 5 : 0;
        }

        public int IntensityLevel
        {
            get => AppEdition.IsPro ? intensityLevel : 0;
            set => intensityLevel = AppEdition.IsPro ? Math.Clamp(value, 0, 10) : 0;
        }

        public bool WasTapped { get; private set; }

        public void Light()
        {
        }
    }

    private sealed class FakeSoundSettings : ISoundSettings
    {
        private int volumeLevel;

        public bool IsEnabled
        {
            get => AppEdition.IsPro && VolumeLevel > 0;
            set => VolumeLevel = AppEdition.IsPro && value ? 4 : 0;
        }

        public int VolumeLevel
        {
            get => AppEdition.IsPro ? volumeLevel : 0;
            set => volumeLevel = AppEdition.IsPro ? Math.Clamp(value, 0, 10) : 0;
        }

        public bool WasClicked { get; private set; }

        public void Click()
        {
        }
    }

    private sealed class FakeNavigationService : INavigationService
    {
        public string? LastRoute { get; private set; }

        public Task GoToAsync(string route)
        {
            LastRoute = route;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSettingsDialog : ISettingsDialog
    {
        public bool WasShown { get; private set; }

        public Task ShowProRoadmapAsync()
        {
            WasShown = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeExternalLauncher : IExternalLauncher
    {
        public string? LastUri { get; private set; }

        public Task OpenAsync(string uri)
        {
            LastUri = uri;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAppInfo : IAppInfoService
    {
        public string VersionText => "Version 1.2 (3)";
    }

    private sealed class FakeUnitConversionStore : IUnitConversionStore
    {
        private readonly Dictionary<UnitCategory, UnitPair> lastPairs = [];

        public List<UnitPair> Favorites { get; private set; } = [];

        public List<UnitConversionRecord> Recent { get; private set; } = [];

        public IReadOnlyList<UnitPair> LoadFavorites()
        {
            return Favorites;
        }

        public IReadOnlyList<UnitConversionRecord> LoadRecent()
        {
            return Recent;
        }

        public UnitPair? LoadLastPair(UnitCategory category)
        {
            return lastPairs.TryGetValue(category, out var pair) ? pair : null;
        }

        public void SaveFavorites(IReadOnlyList<UnitPair> favorites)
        {
            Favorites = favorites.ToList();
        }

        public void SaveRecent(IReadOnlyList<UnitConversionRecord> recent)
        {
            Recent = recent.ToList();
        }

        public void SaveLastPair(UnitPair pair)
        {
            lastPairs[pair.Category] = pair;
        }
    }

    private sealed class FakeCurrencyRateService(CurrencyRateSnapshot? snapshot, bool shouldFail = false) : ICurrencyRateService
    {
        public Task<CurrencyRateSnapshot> GetLatestRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken = default)
        {
            if (shouldFail || snapshot is null)
            {
                throw new InvalidOperationException("No rate");
            }

            return Task.FromResult(snapshot);
        }
    }

    private sealed class FakeCurrencyConversionStore : ICurrencyConversionStore
    {
        private readonly Dictionary<string, CurrencyRateSnapshot> cachedRates = [];

        public List<CurrencyPair> Favorites { get; private set; } = [];

        public List<CurrencyConversionRecord> Recent { get; private set; } = [];

        public IReadOnlyList<CurrencyPair> LoadFavorites()
        {
            return Favorites;
        }

        public IReadOnlyList<CurrencyConversionRecord> LoadRecent()
        {
            return Recent;
        }

        public CurrencyRateSnapshot? LoadCachedRate(string fromCurrency, string toCurrency)
        {
            return cachedRates.TryGetValue($"{fromCurrency}:{toCurrency}", out var snapshot) ? snapshot : null;
        }

        public void SaveFavorites(IReadOnlyList<CurrencyPair> favorites)
        {
            Favorites = favorites.ToList();
        }

        public void SaveRecent(IReadOnlyList<CurrencyConversionRecord> recent)
        {
            Recent = recent.ToList();
        }

        public void SaveCachedRate(CurrencyRateSnapshot snapshot)
        {
            cachedRates[$"{snapshot.FromCurrency}:{snapshot.ToCurrency}"] = snapshot;
        }
    }

    private static string CurrencyLocalize(string key)
    {
        return key switch
        {
            "Currency_Rate_NotLoaded" => "Rate not loaded",
            "Currency_Rate_Updated" => "1 {0} = {2} {1} · Updated {3}",
            "Currency_Rate_Cached" => "1 {0} = {2} {1} · Cached {3}",
            "Error_Currency_Input" => "Enter an amount",
            "Error_Currency_RateUnavailable" => "Rate unavailable",
            _ => key
        };
    }

    private sealed class FakeClipboardService : IClipboardService
    {
        public string Text { get; private set; } = string.Empty;

        public Task SetTextAsync(string text)
        {
            Text = text;
            return Task.CompletedTask;
        }

        public Task<string?> GetTextAsync() => Task.FromResult<string?>(Text);
    }

    private sealed class FakeGraphExportService : IGraphExportService
    {
        public bool WasCalled { get; private set; }

        public Task SharePngAsync(IReadOnlyList<Calculator.Core.GraphSeries> series, Calculator.Core.GraphViewport viewport)
        {
            WasCalled = true;
            return Task.CompletedTask;
        }
    }
}
