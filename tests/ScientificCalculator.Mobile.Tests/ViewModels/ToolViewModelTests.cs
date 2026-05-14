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

        Assert.NotEmpty(vm.Categories);
        Assert.NotEmpty(vm.Units);
        Assert.Equal("1", vm.ValueText);
    }

    [Fact]
    public void UnitConverter_ConvertsLength()
    {
        var vm = new UnitConverterViewModel { ValueText = "1000" };
        vm.SelectedCategory = UnitCategory.Length;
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

        vm.SelectedCategory = UnitCategory.Temperature;

        Assert.Contains("C", vm.Units);
    }

    [Fact]
    public void UnitConverter_SameUnitReturnsInput()
    {
        var vm = new UnitConverterViewModel { ValueText = "42", FromUnit = "m", ToUnit = "m" };

        vm.ConvertCommand.Execute(null);

        Assert.Equal("42", vm.ResultText);
    }

    [Fact]
    public void Statistics_CalculatesDefaultDataset()
    {
        var vm = new StatisticsViewModel();

        vm.CalculateCommand.Execute(null);

        Assert.Equal(8, vm.Results.Count);
        Assert.Contains(vm.Results, row => row.LabelKey == "Stats_Mean" && row.Value == "3");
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
    public void Graph_DefaultFunctionGeneratesPoints()
    {
        var vm = new GraphViewModel();

        vm.PlotCommand.Execute(null);

        Assert.NotEmpty(vm.Points);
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
        var vm = new GraphViewModel { ExpressionText = "2*x+1", XMinText = "0", XMaxText = "1", StepText = "1" };

        vm.PlotCommand.Execute(null);

        Assert.Contains(vm.Points, point => point.X == 1 && point.Y == 3);
    }

    [Fact]
    public void Graph_UnknownExpressionSetsError()
    {
        var vm = new GraphViewModel { ExpressionText = "sin(x)" };

        vm.PlotCommand.Execute(null);

        Assert.NotEmpty(vm.ErrorText);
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
}
