using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class GraphViewModel : ObservableObject, IDisposable
{
    private readonly GraphSeriesGenerator generator;
    private readonly IGraphExportService? exportService;
    private readonly Func<string, string> localize;
    private readonly IThemeService? themeService;
    private readonly Func<string, Color?>? colorLookup;
    private bool disposed;

    public GraphViewModel()
        : this(new GraphSeriesGenerator(), null, key => key, null, null)
    {
    }

    public GraphViewModel(GraphSeriesGenerator generator, IGraphExportService? exportService, Func<string, string> localize)
        : this(generator, exportService, localize, null, null)
    {
    }

    public GraphViewModel(GraphSeriesGenerator generator, IGraphExportService? exportService, Func<string, string> localize, IThemeService? themeService)
        : this(generator, exportService, localize, themeService, null)
    {
    }

    public GraphViewModel(GraphSeriesGenerator generator, IGraphExportService? exportService, Func<string, string> localize, IThemeService? themeService, Func<string, Color?>? colorLookup)
    {
        this.generator = generator;
        this.exportService = exportService;
        this.localize = localize;
        this.themeService = themeService;
        this.colorLookup = colorLookup;
        Functions =
        [
            new GraphFunctionInput("sin(x)", string.Empty, true),
            new GraphFunctionInput("cos(x)", string.Empty, false),
            new GraphFunctionInput("tan(x)", string.Empty, false),
            new GraphFunctionInput("x^2", string.Empty, false)
        ];
        RefreshThemeColors();
        if (this.themeService is not null)
        {
            this.themeService.ThemeChanged += OnThemeChanged;
        }
        Plot();
    }

    public event EventHandler? RedrawRequested;

    private static readonly Color[] DefaultSeriesColors = [Colors.DodgerBlue, Colors.ForestGreen, Colors.IndianRed, Colors.MediumPurple];

    public Color GridColor { get; private set; } = Color.FromArgb("#334D5C");

    public Color AxisColor { get; private set; } = Color.FromArgb("#93A1A1");

    public Color AxisLabelColor { get; private set; } = Color.FromArgb("#DCE6D3");

    public Color LegendBackgroundColor { get; private set; } = Color.FromArgb("#F5F0DC");

    public Color LegendTextColor { get; private set; } = Color.FromArgb("#2E332C");

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (themeService is not null)
        {
            themeService.ThemeChanged -= OnThemeChanged;
        }

        RedrawRequested = null;
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        RefreshThemeColors();
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshThemeColors()
    {
        GridColor = ResolveColor("GraphGridLine", GridColor);
        AxisColor = ResolveColor("GraphAxisLine", AxisColor);
        AxisLabelColor = ResolveColor("GraphAxisLabel", AxisLabelColor);
        LegendBackgroundColor = ResolveColor("GraphLegendBackground", LegendBackgroundColor);
        LegendTextColor = ResolveColor("GraphLegendText", LegendTextColor);
        for (var i = 0; i < Functions.Count; i++)
        {
            Functions[i].Color = ResolveColor($"GraphSeries{i + 1}", DefaultSeriesColors[i]).ToArgbHex(includeAlpha: false);
        }
    }

    private Color ResolveColor(string key, Color fallback)
    {
        return colorLookup?.Invoke(key) ?? fallback;
    }

    [ObservableProperty]
    private string xMinText = "-10";

    [ObservableProperty]
    private string xMaxText = "10";

    [ObservableProperty]
    private string yMinText = "-5";

    [ObservableProperty]
    private string yMaxText = "5";

    [ObservableProperty]
    private string stepText = "0.1";

    [ObservableProperty]
    private string errorText = string.Empty;

    [ObservableProperty]
    private string traceText = string.Empty;

    [ObservableProperty]
    private string graphDescription = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<GraphSeries> series = [];

    [ObservableProperty]
    private GraphViewport viewport = new(-10m, 10m, -5m, 5m, 1000, 600);

    public ObservableCollection<GraphFunctionInput> Functions { get; }

    public ObservableCollection<GraphPoint> Points { get; } = [];

    [RelayCommand]
    private void Plot()
    {
        Points.Clear();
        ErrorText = string.Empty;
        if (!TryReadViewport(out var xMin, out var xMax, out var yMin, out var yMax, out var step))
        {
            ErrorText = localize("Error_Graph_Range");
            return;
        }

        try
        {
            Viewport = new GraphViewport(xMin, xMax, yMin, yMax, Viewport.Width, Viewport.Height);
            Series = generator.Generate(Functions.Select(item => new GraphFunction(item.Expression, item.IsEnabled, item.Color)), xMin, xMax, step);
            foreach (var point in Series.FirstOrDefault()?.Samples.Where(sample => sample.Y is not null).Take(300) ?? [])
            {
                Points.Add(new GraphPoint((double)point.X, (double)point.Y!.Value));
            }

            GraphDescription = string.Format(CultureInfo.InvariantCulture, localize("A11y_Graph_Canvas"), Series.Count, xMin, xMax, yMin, yMax);
        }
        catch (InvalidOperationException)
        {
            Series = [];
            ErrorText = localize("Error_Graph_Expression");
        }
    }

    [RelayCommand]
    private async Task SharePngAsync()
    {
        if (exportService is not null && Series.Count > 0)
        {
            await exportService.SharePngAsync(Series, Viewport);
        }
    }

    public void Resize(double width, double height)
    {
        if (width > 0 && height > 0)
        {
            Viewport = Viewport with { Width = width, Height = height };
        }
    }

    public void Pan(double totalX, double totalY)
    {
        Viewport = Viewport.Pan(totalX, totalY);
        ApplyViewportText();
        Plot();
    }

    public void Zoom(double scale)
    {
        if (scale <= 0)
        {
            return;
        }

        var centerX = (Viewport.XMin + Viewport.XMax) / 2m;
        var centerY = (Viewport.YMin + Viewport.YMax) / 2m;
        Viewport = Viewport.Zoom((decimal)scale, centerX, centerY);
        ApplyViewportText();
        Plot();
    }

    public void Trace(double screenX, double screenY)
    {
        var world = Viewport.ScreenToWorld(screenX, screenY);
        var nearest = Series.SelectMany(item => item.Samples)
            .Where(sample => sample.Y is not null)
            .OrderBy(sample => Math.Abs(sample.X - world.X))
            .FirstOrDefault();
        TraceText = nearest is null
            ? string.Empty
            : string.Format(CultureInfo.InvariantCulture, "x={0:G6}, y={1:G6}", nearest.X, nearest.Y);
    }

    private bool TryReadViewport(out decimal xMin, out decimal xMax, out decimal yMin, out decimal yMax, out decimal step)
    {
        xMin = xMax = yMin = yMax = step = 0m;
        return decimal.TryParse(XMinText, NumberStyles.Float, CultureInfo.InvariantCulture, out xMin)
            && decimal.TryParse(XMaxText, NumberStyles.Float, CultureInfo.InvariantCulture, out xMax)
            && decimal.TryParse(YMinText, NumberStyles.Float, CultureInfo.InvariantCulture, out yMin)
            && decimal.TryParse(YMaxText, NumberStyles.Float, CultureInfo.InvariantCulture, out yMax)
            && decimal.TryParse(StepText, NumberStyles.Float, CultureInfo.InvariantCulture, out step)
            && xMax > xMin
            && yMax > yMin
            && step > 0m;
    }

    private void ApplyViewportText()
    {
        XMinText = Viewport.XMin.ToString("G6", CultureInfo.InvariantCulture);
        XMaxText = Viewport.XMax.ToString("G6", CultureInfo.InvariantCulture);
        YMinText = Viewport.YMin.ToString("G6", CultureInfo.InvariantCulture);
        YMaxText = Viewport.YMax.ToString("G6", CultureInfo.InvariantCulture);
    }
}

public sealed partial class GraphFunctionInput(string expression, string color, bool isEnabled) : ObservableObject
{
    [ObservableProperty]
    private string expression = expression;

    [ObservableProperty]
    private string color = color;

    [ObservableProperty]
    private bool isEnabled = isEnabled;
}

public sealed record GraphPoint(double X, double Y);
