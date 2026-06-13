using Calculator.Core;
using Microsoft.Maui.Graphics;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class GraphViewModelThemeTests
{
    [Fact]
    public void ThemeChanged_TriggersRedrawAndRefreshesColors()
    {
        var themeService = new FakeThemeService();
        var palette = new Dictionary<string, Color>
        {
            ["GraphGridLine"] = Color.FromArgb("#111111"),
            ["GraphAxisLine"] = Color.FromArgb("#222222"),
            ["GraphAxisLabel"] = Color.FromArgb("#333333"),
            ["GraphLegendBackground"] = Color.FromArgb("#444444"),
            ["GraphLegendText"] = Color.FromArgb("#555555"),
            ["GraphSeries1"] = Color.FromArgb("#666666"),
            ["GraphSeries2"] = Color.FromArgb("#777777"),
            ["GraphSeries3"] = Color.FromArgb("#888888"),
            ["GraphSeries4"] = Color.FromArgb("#999999")
        };
        var vm = new GraphViewModel(
            new GraphSeriesGenerator(),
            exportService: null,
            localize: key => key,
            themeService: themeService,
            colorLookup: key => palette.TryGetValue(key, out var color) ? color : null);

        var redrawCount = 0;
        vm.RedrawRequested += (_, _) => redrawCount++;

        palette["GraphGridLine"] = Color.FromArgb("#ABCDEF");
        palette["GraphSeries1"] = Color.FromArgb("#123456");
        themeService.RaiseThemeChanged(CalculatorTheme.PureDark);

        Assert.Equal(1, redrawCount);
        Assert.Equal("#FFABCDEF", vm.GridColor.ToArgbHex(includeAlpha: true));
        Assert.Equal("#123456", vm.Functions[0].Color);
    }

    [Fact]
    public void Constructor_UsesFallbackColorsWhenLookupReturnsNull()
    {
        var vm = new GraphViewModel(
            new GraphSeriesGenerator(),
            exportService: null,
            localize: key => key,
            themeService: null,
            colorLookup: _ => null);

        Assert.NotNull(vm.GridColor);
        Assert.NotNull(vm.AxisColor);
        Assert.NotNull(vm.AxisLabelColor);
        Assert.NotNull(vm.LegendBackgroundColor);
        Assert.NotNull(vm.LegendTextColor);
        Assert.False(string.IsNullOrWhiteSpace(vm.Functions[0].Color));
        Assert.False(string.IsNullOrWhiteSpace(vm.Functions[1].Color));
    }

    [Fact]
    public void Dispose_UnsubscribesFromThemeService()
    {
        var themeService = new FakeThemeService();
        var vm = new GraphViewModel(
            new GraphSeriesGenerator(),
            exportService: null,
            localize: key => key,
            themeService: themeService,
            colorLookup: _ => Color.FromArgb("#000000"));

        var redrawCount = 0;
        vm.RedrawRequested += (_, _) => redrawCount++;
        vm.Dispose();

        themeService.RaiseThemeChanged(CalculatorTheme.BrushedAluminum);

        Assert.Equal(0, redrawCount);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        var themeService = new FakeThemeService();
        var vm = new GraphViewModel(
            new GraphSeriesGenerator(),
            exportService: null,
            localize: key => key,
            themeService: themeService,
            colorLookup: _ => Color.FromArgb("#000000"));

        vm.Dispose();
        vm.Dispose();

        themeService.RaiseThemeChanged(CalculatorTheme.EngineerWorkstation);
        Assert.Equal("#000000", vm.Functions[0].Color);
    }

    private sealed class FakeThemeService : IThemeService
    {
        public CalculatorTheme CurrentTheme { get; private set; } = CalculatorTheme.ClassicGreen;

        public IReadOnlyList<CalculatorTheme> Themes { get; } =
        [
            CalculatorTheme.ClassicGreen,
            CalculatorTheme.PureDark,
            CalculatorTheme.BrushedAluminum,
            CalculatorTheme.EngineerWorkstation
        ];

        public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        public void ApplyTheme(CalculatorTheme theme)
        {
            CurrentTheme = theme;
            RaiseThemeChanged(theme);
        }

        public void RaiseThemeChanged(CalculatorTheme theme)
        {
            ThemeChanged?.Invoke(this, new ThemeChangedEventArgs(theme));
        }
    }
}
