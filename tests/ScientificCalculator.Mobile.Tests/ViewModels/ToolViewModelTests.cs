using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class ToolViewModelTests
{
    [Fact]
    public void Settings_LoadsAvailableThemesAndCurrentSelection()
    {
        var vm = CreateSettingsViewModel();

        Assert.Equal(4, vm.ThemeOptions.Count);
        Assert.Equal(CalculatorTheme.PureDark, vm.SelectedTheme!.Theme);
        Assert.Contains("1.2", vm.VersionText);
    }

    [Fact]
    public void Settings_SelectingThemeAppliesTheme()
    {
        var themeService = new FakeThemeService();
        var vm = CreateSettingsViewModel(themeService);

        vm.SelectedTheme = vm.ThemeOptions.Single(option => option.Theme == CalculatorTheme.Sepia);

        Assert.Equal(CalculatorTheme.Sepia, themeService.CurrentTheme);
    }

    [Fact]
    public void Settings_TogglingHapticsPersistsState()
    {
        var haptics = new FakeHapticSettings();
        var vm = CreateSettingsViewModel(haptics: haptics);

        vm.HapticsEnabled = true;

        Assert.True(haptics.IsEnabled);
        Assert.True(haptics.WasTapped);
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
    public async Task Settings_ProRoadmapShowsDialog()
    {
        var dialog = new FakeSettingsDialog();
        var vm = CreateSettingsViewModel(dialog: dialog);

        await vm.ShowProRoadmapCommand.ExecuteAsync(null);

        Assert.True(dialog.WasShown);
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

        Assert.Equal("1", vm.ResultText);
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

        Assert.Equal("42", vm.ResultText);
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
    public async Task UnitConverter_ConvertsAfterInputDebounce()
    {
        var vm = new UnitConverterViewModel();
        vm.FromUnit = "m";
        vm.ToUnit = "cm";

        vm.ValueText = "2";
        await Task.Delay(150);

        Assert.Equal("200", vm.ResultText);
    }

    [Fact]
    public void Statistics_CalculatesDefaultDataset()
    {
        var vm = new StatisticsViewModel();

        vm.CalculateCommand.Execute(null);

        Assert.Equal(18, vm.Results.Count);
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
    public void Statistics_TwoVariableCalculatesRegression()
    {
        var vm = new StatisticsViewModel { PairsText = "1,1\n2,2\n3,3" };

        vm.ShowTwoVariableCommand.Execute(null);

        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Slope" && row.Value == "1");
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_RSquared" && row.Value == "1");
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
    public void Graph_SinExpressionGeneratesSeries()
    {
        var vm = new GraphViewModel();

        vm.PlotCommand.Execute(null);

        Assert.Empty(vm.ErrorText);
        Assert.NotEmpty(vm.Series[0].Samples);
    }

    [Fact]
    public void Graph_TraceSetsNearestPointLabel()
    {
        var vm = new GraphViewModel();

        vm.Trace(500, 300);

        Assert.Contains("x=", vm.TraceText);
    }

    [Fact]
    public void Graph_TraceAutoSelectsNearestEnabledSeries()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.Functions[1].Expression = "x+2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);

        vm.StartTrace(500, 180);

        Assert.True(vm.IsTraceVisible);
        Assert.Equal(1, vm.ActiveTraceSeriesIndex);
        Assert.Equal("x+2", vm.TraceExpression);
        Assert.Contains("y=2", vm.TraceText);
    }

    [Fact]
    public void Graph_TraceRespectsPinnedSeries()
    {
        var vm = new GraphViewModel();
        vm.Resize(1000, 600);
        vm.Functions[0].Expression = "x";
        vm.Functions[1].Expression = "x+2";
        vm.Functions[1].IsEnabled = true;
        vm.PlotCommand.Execute(null);
        vm.SelectTraceSeriesCommand.Execute(0);

        vm.StartTrace(500, 180);

        Assert.Equal(0, vm.ActiveTraceSeriesIndex);
        Assert.Equal("x", vm.TraceExpression);
        Assert.Contains("y=0", vm.TraceText);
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
        FakeNavigationService? navigation = null,
        FakeSettingsDialog? dialog = null)
    {
        return new SettingsViewModel(
            themeService ?? new FakeThemeService(),
            haptics ?? new FakeHapticSettings(),
            new FakeSoundSettings(),
            navigation ?? new FakeNavigationService(),
            dialog ?? new FakeSettingsDialog(),
            new FakeExternalLauncher(),
            new FakeAppInfo(),
            key => key);
    }

    private sealed class FakeThemeService : IThemeService
    {
        public CalculatorTheme CurrentTheme { get; private set; } = CalculatorTheme.PureDark;

        public IReadOnlyList<CalculatorTheme> Themes { get; } =
            [CalculatorTheme.CasioGreen, CalculatorTheme.PureDark, CalculatorTheme.SolarLight, CalculatorTheme.Sepia];

        public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        public void ApplyTheme(CalculatorTheme theme)
        {
            CurrentTheme = theme;
            ThemeChanged?.Invoke(this, new ThemeChangedEventArgs(theme));
        }
    }

    private sealed class FakeHapticSettings : IHapticSettings
    {
        public bool IsEnabled { get; set; }

        public bool WasTapped { get; private set; }

        public void Light()
        {
            WasTapped = true;
        }
    }

    private sealed class FakeSoundSettings : ISoundSettings
    {
        public bool IsEnabled { get; set; }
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
        public Task OpenAsync(string uri)
        {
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

    private sealed class FakeClipboardService : IClipboardService
    {
        public string Text { get; private set; } = string.Empty;

        public Task SetTextAsync(string text)
        {
            Text = text;
            return Task.CompletedTask;
        }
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
