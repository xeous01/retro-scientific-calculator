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
    private bool isTraceVisible;

    [ObservableProperty]
    private string traceExpression = string.Empty;

    [ObservableProperty]
    private string traceColor = "#2F80ED";

    [ObservableProperty]
    private double traceScreenX;

    [ObservableProperty]
    private double traceScreenY;

    [ObservableProperty]
    private int activeTraceSeriesIndex = -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InteractionModeText))]
    private bool isMoveMode;

    [ObservableProperty]
    private int pinnedTraceSeriesIndex = -1;

    [ObservableProperty]
    private string graphDescription = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<GraphSeries> series = [];

    [ObservableProperty]
    private GraphViewport viewport = new(-10m, 10m, -5m, 5m, 1000, 600);

    public ObservableCollection<GraphFunctionInput> Functions { get; }

    public ObservableCollection<GraphPoint> Points { get; } = [];

    public string InteractionModeText => IsMoveMode ? localize("Graph_Move") : localize("Graph_Trace");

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
            RefreshTraceAfterReplot();
        }
        catch (InvalidOperationException)
        {
            Series = [];
            ErrorText = localize("Error_Graph_Expression");
            ClearTrace();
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
        ZoomAround(centerX, centerY, scale);
    }

    public void ZoomAt(double screenX, double screenY, double scale)
    {
        if (scale <= 0)
        {
            return;
        }

        var center = Viewport.ScreenToWorld(screenX, screenY);
        ZoomAround(center.X, center.Y ?? 0m, scale);
    }

    public void Trace(double screenX, double screenY)
    {
        StartTrace(screenX, screenY);
    }

    public void StartTrace(double screenX, double screenY)
    {
        int? lockedIndex = PinnedTraceSeriesIndex >= 0 ? PinnedTraceSeriesIndex : null;
        UpdateTrace(screenX, screenY, lockedIndex);
    }

    public void DragTrace(double screenX, double screenY)
    {
        int? lockedIndex = ActiveTraceSeriesIndex >= 0 ? ActiveTraceSeriesIndex : PinnedTraceSeriesIndex >= 0 ? PinnedTraceSeriesIndex : null;
        UpdateTrace(screenX, screenY, lockedIndex);
    }

    [RelayCommand]
    private void SelectTraceSeries(object? parameter)
    {
        PinnedTraceSeriesIndex = ParseTraceSeriesParameter(parameter);
        if (PinnedTraceSeriesIndex < 0)
        {
            return;
        }

        if (IsTraceVisible)
        {
            UpdateTrace(TraceScreenX, TraceScreenY, PinnedTraceSeriesIndex);
        }
    }

    [RelayCommand]
    private void SelectAutoTrace()
    {
        PinnedTraceSeriesIndex = -1;
    }

    [RelayCommand]
    private void ToggleInteractionMode()
    {
        IsMoveMode = !IsMoveMode;
    }

    [RelayCommand]
    private void ZoomIn()
    {
        Zoom(1.25);
    }

    [RelayCommand]
    private void ZoomOut()
    {
        Zoom(0.8);
    }

    [RelayCommand]
    private void ResetViewport()
    {
        Viewport = new GraphViewport(-10m, 10m, -5m, 5m, Viewport.Width, Viewport.Height);
        ApplyViewportText();
        Plot();
    }

    private void ZoomAround(decimal centerX, decimal centerY, double scale)
    {
        Viewport = Viewport.Zoom((decimal)scale, centerX, centerY);
        ApplyViewportText();
        Plot();
    }

    private void UpdateTrace(double screenX, double screenY, int? lockedSeriesIndex)
    {
        var world = Viewport.ScreenToWorld(screenX, screenY);
        var candidates = Series.Select((series, index) => new { series, index })
            .Where(item => lockedSeriesIndex is null || item.index == lockedSeriesIndex.Value)
            .SelectMany(item => item.series.Samples
                .Where(sample => sample.Y is not null)
                .Select(sample =>
                {
                    var point = Viewport.WorldToScreen(sample.X, sample.Y!.Value);
                    var dx = point.X - screenX;
                    var dy = point.Y - screenY;
                    return new
                    {
                        item.series,
                        item.index,
                        sample,
                        point,
                        distance = Math.Sqrt(dx * dx + dy * dy)
                    };
                }))
            .OrderBy(candidate => lockedSeriesIndex is null ? candidate.distance : Math.Abs(candidate.point.X - screenX))
            .ToList();

        var nearest = candidates.FirstOrDefault();
        if (nearest is null)
        {
            ClearTrace();
            return;
        }

        ActiveTraceSeriesIndex = nearest.index;
        TraceExpression = nearest.series.Expression;
        TraceColor = nearest.series.Color;
        TraceScreenX = nearest.point.X;
        TraceScreenY = nearest.point.Y;
        IsTraceVisible = true;
        TraceText = string.Format(CultureInfo.InvariantCulture, "{0}  x={1:G6}, y={2:G6}", TraceExpression, nearest.sample.X, nearest.sample.Y);
    }

    private void RefreshTraceAfterReplot()
    {
        if (!IsTraceVisible)
        {
            return;
        }

        int? lockedIndex = ActiveTraceSeriesIndex >= 0 ? ActiveTraceSeriesIndex : PinnedTraceSeriesIndex >= 0 ? PinnedTraceSeriesIndex : null;
        UpdateTrace(TraceScreenX, TraceScreenY, lockedIndex);
    }

    private void ClearTrace()
    {
        IsTraceVisible = false;
        ActiveTraceSeriesIndex = -1;
        TraceText = string.Empty;
        TraceExpression = string.Empty;
    }

    private static int ParseTraceSeriesParameter(object? parameter)
    {
        if (parameter is int intValue)
        {
            return intValue;
        }

        return int.TryParse(parameter?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : -1;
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
