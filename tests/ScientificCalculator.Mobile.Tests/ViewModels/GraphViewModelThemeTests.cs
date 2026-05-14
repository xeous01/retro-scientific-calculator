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
            ["GraphLegendText"] = Color.FromArgb("#555555")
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
        themeService.RaiseThemeChanged(CalculatorTheme.PureDark);

        Assert.Equal(1, redrawCount);
        Assert.Equal("#FFABCDEF", vm.GridColor.ToArgbHex(includeAlpha: true));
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

        themeService.RaiseThemeChanged(CalculatorTheme.Sepia);

        Assert.Equal(0, redrawCount);
    }

    private sealed class FakeThemeService : IThemeService
    {
        public CalculatorTheme CurrentTheme { get; private set; } = CalculatorTheme.CasioGreen;

        public IReadOnlyList<CalculatorTheme> Themes { get; } =
        [
            CalculatorTheme.CasioGreen,
            CalculatorTheme.PureDark,
            CalculatorTheme.SolarLight,
            CalculatorTheme.Sepia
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
