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
    private const double ActiveTraceButtonOpacity = 1d;
    private const double DisabledTraceButtonOpacity = 0.28d;
    private const string TransparentButtonBackground = "Transparent";
    private const string SelectedTraceTextColor = "#FFFFFF";
    private const string SelectedZoomButtonBackground = "#4F7FD8";
    private const string SelectedZoomButtonTextColor = "#FFFFFF";
    private readonly GraphSeriesGenerator generator;
    private readonly IGraphExportService? exportService;
    private readonly Func<string, string> localize;
    private readonly IThemeService? themeService;
    private readonly Func<string, Color?>? colorLookup;
    private bool disposed;
    private bool suppressAutoPlot;
    private decimal? traceWorldX;
    private GraphFunctionInput? activeGraphExpression;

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
        foreach (var function in Functions)
        {
            function.PropertyChanged += OnFunctionPropertyChanged;
        }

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

        foreach (var function in Functions)
        {
            function.PropertyChanged -= OnFunctionPropertyChanged;
        }

        RedrawRequested = null;
    }

    private void OnFunctionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GraphFunctionInput.IsEnabled) or nameof(GraphFunctionInput.Expression))
        {
            PlotCore(resetTraceToCenter: false);
            UpdateTraceButtonState();
        }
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

        UpdateTraceButtonState();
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
    private string traceXText = "0";

    [ObservableProperty]
    private bool isTraceVisible;

    [ObservableProperty]
    private bool isTraceOverlayEnabled = true;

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
    private int pinnedTraceSeriesIndex = -1;

    [ObservableProperty]
    private double trace1ButtonOpacity = ActiveTraceButtonOpacity;

    [ObservableProperty]
    private double trace2ButtonOpacity = DisabledTraceButtonOpacity;

    [ObservableProperty]
    private double trace3ButtonOpacity = DisabledTraceButtonOpacity;

    [ObservableProperty]
    private double trace4ButtonOpacity = DisabledTraceButtonOpacity;

    [ObservableProperty]
    private string trace1ButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string trace2ButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string trace3ButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string trace4ButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string trace1ButtonTextColor = "#2F80ED";

    [ObservableProperty]
    private string trace2ButtonTextColor = "#27AE60";

    [ObservableProperty]
    private string trace3ButtonTextColor = "#EB5757";

    [ObservableProperty]
    private string trace4ButtonTextColor = "#9B51E0";

    [ObservableProperty]
    private string graphDescription = string.Empty;

    [ObservableProperty]
    private AngleMode angleMode = AngleMode.Radians;

    [ObservableProperty]
    private string angleModeText = "TRIG RAD";

    [ObservableProperty]
    private GraphZoomAxisMode zoomAxisMode = GraphZoomAxisMode.XY;

    [ObservableProperty]
    private string zoomXyButtonBackgroundColor = SelectedZoomButtonBackground;

    [ObservableProperty]
    private string zoomXButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string zoomYButtonBackgroundColor = TransparentButtonBackground;

    [ObservableProperty]
    private string zoomXyButtonTextColor = SelectedZoomButtonTextColor;

    [ObservableProperty]
    private string zoomXButtonTextColor = "#4F7FD8";

    [ObservableProperty]
    private string zoomYButtonTextColor = "#4F7FD8";

    [ObservableProperty]
    private bool isGraphExpressionPadVisible;

    [ObservableProperty]
    private IReadOnlyList<GraphSeries> series = [];

    [ObservableProperty]
    private GraphViewport viewport = new(-10m, 10m, -5m, 5m, 1000, 600);

    public ObservableCollection<GraphFunctionInput> Functions { get; }

    public ObservableCollection<GraphPoint> Points { get; } = [];

    [RelayCommand]
    private void Plot()
    {
        PlotCore(resetTraceToCenter: true);
    }

    private void PlotCore(bool resetTraceToCenter)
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
            Series = generator.Generate(Functions.Select(item => new GraphFunction(item.Expression, item.IsEnabled, item.Color)), xMin, xMax, step, AngleMode.Radians);
            foreach (var point in Series.FirstOrDefault()?.Samples.Where(sample => sample.Y is not null).Take(300) ?? [])
            {
                Points.Add(new GraphPoint((double)point.X, (double)point.Y!.Value));
            }

            GraphDescription = string.Format(CultureInfo.InvariantCulture, localize("A11y_Graph_Canvas"), Series.Count, xMin, xMax, yMin, yMax);
            if (resetTraceToCenter || traceWorldX is null)
            {
                SetTraceX((Viewport.XMin + Viewport.XMax) / 2m);
            }
            else
            {
                RefreshTraceAfterReplot();
            }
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
            RefreshTraceAfterResize();
        }
    }

    public void Pan(double totalX, double totalY)
    {
        Viewport = Viewport.Pan(totalX, totalY);
        ApplyViewportTextWithoutAutoPlot();
        PlotCore(resetTraceToCenter: false);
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

    public void ZoomAtFromViewport(GraphViewport sourceViewport, double screenX, double screenY, double scale)
    {
        ZoomAtFromViewport(sourceViewport, screenX, screenY, scale, scale);
    }

    public void ZoomAtFromViewport(GraphViewport sourceViewport, double screenX, double screenY, double scaleX, double scaleY)
    {
        if (scaleX <= 0 || scaleY <= 0)
        {
            return;
        }

        var center = sourceViewport.ScreenToWorld(screenX, screenY);
        Viewport = sourceViewport.Zoom((decimal)scaleX, (decimal)scaleY, center.X, center.Y ?? 0m);
        ApplyViewportTextWithoutAutoPlot();
        PlotCore(resetTraceToCenter: false);
    }

    [RelayCommand]
    private void SelectTraceSeries(object? parameter)
    {
        var selectedIndex = ParseTraceSeriesParameter(parameter);
        if (!IsTraceFunctionAvailable(selectedIndex))
        {
            return;
        }

        if (ActiveTraceSeriesIndex == selectedIndex && IsTraceVisible)
        {
            PinnedTraceSeriesIndex = selectedIndex;
            IsTraceOverlayEnabled = !IsTraceOverlayEnabled;
            UpdateTraceButtonState();
            RedrawRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsTraceOverlayEnabled = true;
        PinnedTraceSeriesIndex = selectedIndex;
        ActiveTraceSeriesIndex = selectedIndex;
        SetTraceXInsideViewportForSeries(selectedIndex);
    }

    [RelayCommand]
    private void StepTraceLeft()
    {
        StepTrace(-1m);
    }

    [RelayCommand]
    private void StepTraceRight()
    {
        StepTrace(1m);
    }

    [RelayCommand]
    private void ToggleAngleMode()
    {
        AngleMode = AngleMode == AngleMode.Degrees ? AngleMode.Radians : AngleMode.Degrees;
        AngleModeText = AngleMode == AngleMode.Degrees ? "TRIG DEG" : "TRIG RAD";
        RefreshTraceAfterResize();
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SetTraceXToPi()
    {
        SetTraceX((decimal)Math.PI);
    }

    [RelayCommand]
    private void SelectZoomAxis(object? parameter)
    {
        ZoomAxisMode = parameter?.ToString()?.ToUpperInvariant() switch
        {
            "X" => GraphZoomAxisMode.X,
            "Y" => GraphZoomAxisMode.Y,
            _ => GraphZoomAxisMode.XY
        };
        UpdateZoomButtonState();
    }

    [RelayCommand]
    private void ApplyTraceX()
    {
        if (!decimal.TryParse(TraceXText, NumberStyles.Float, CultureInfo.InvariantCulture, out var x))
        {
            ErrorText = localize("Error_Graph_Range");
            return;
        }

        ErrorText = string.Empty;
        SetTraceX(DisplayXToWorldX(x));
    }

    public void FocusGraphExpression(GraphFunctionInput? function)
    {
        if (function is null || !Functions.Contains(function))
        {
            return;
        }

        activeGraphExpression = function;
        function.CursorPosition = Math.Clamp(function.CursorPosition, 0, function.Expression.Length);
        function.SelectionLength = Math.Clamp(function.SelectionLength, 0, function.Expression.Length - function.CursorPosition);
        IsGraphExpressionPadVisible = true;
    }

    [RelayCommand]
    private void InsertGraphExpressionToken(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return;
        }

        var function = GetActiveGraphExpression();
        if (function is null)
        {
            return;
        }

        InsertTokenAtActiveGraphExpression(function, token);
    }

    [RelayCommand]
    private void GraphExpressionBackspace()
    {
        var function = GetActiveGraphExpression();
        if (function is null)
        {
            return;
        }

        var cursor = Math.Clamp(function.CursorPosition, 0, function.Expression.Length);
        var selectionLength = Math.Clamp(function.SelectionLength, 0, function.Expression.Length - cursor);
        if (selectionLength > 0)
        {
            function.Expression = string.Concat(
                function.Expression.AsSpan(0, cursor),
                function.Expression.AsSpan(cursor + selectionLength));
            function.CursorPosition = cursor;
        }
        else if (cursor > 0)
        {
            function.Expression = string.Concat(
                function.Expression.AsSpan(0, cursor - 1),
                function.Expression.AsSpan(cursor));
            function.CursorPosition = cursor - 1;
        }

        function.SelectionLength = 0;
    }

    [RelayCommand]
    private void ClearGraphExpression()
    {
        var function = GetActiveGraphExpression();
        if (function is null)
        {
            return;
        }

        function.Expression = string.Empty;
        function.CursorPosition = 0;
        function.SelectionLength = 0;
    }

    [RelayCommand]
    private void DoneGraphExpression()
    {
        IsGraphExpressionPadVisible = false;
        PlotCore(resetTraceToCenter: true);
    }

    [RelayCommand]
    private void MoveGraphExpressionCursorLeft()
    {
        var function = GetActiveGraphExpression();
        if (function is null)
        {
            return;
        }

        function.CursorPosition = Math.Max(0, function.CursorPosition - 1);
        function.SelectionLength = 0;
    }

    [RelayCommand]
    private void MoveGraphExpressionCursorRight()
    {
        var function = GetActiveGraphExpression();
        if (function is null)
        {
            return;
        }

        function.CursorPosition = Math.Min(function.Expression.Length, function.CursorPosition + 1);
        function.SelectionLength = 0;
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
        ApplyViewportTextWithoutAutoPlot();
        PlotCore(resetTraceToCenter: false);
    }

    private void ZoomAround(decimal centerX, decimal centerY, double scale)
    {
        Viewport = Viewport.Zoom((decimal)scale, centerX, centerY);
        ApplyViewportTextWithoutAutoPlot();
        PlotCore(resetTraceToCenter: false);
    }

    private GraphFunctionInput? GetActiveGraphExpression()
    {
        if (activeGraphExpression is not null && Functions.Contains(activeGraphExpression))
        {
            FocusGraphExpression(activeGraphExpression);
            return activeGraphExpression;
        }

        var fallback = Functions.FirstOrDefault(function => function.IsEnabled) ?? Functions.FirstOrDefault();
        FocusGraphExpression(fallback);
        return fallback;
    }

    private static void InsertTokenAtActiveGraphExpression(GraphFunctionInput function, string token)
    {
        var cursor = Math.Clamp(function.CursorPosition, 0, function.Expression.Length);
        var selectionLength = Math.Clamp(function.SelectionLength, 0, function.Expression.Length - cursor);
        function.Expression = string.Concat(
            function.Expression.AsSpan(0, cursor),
            token,
            function.Expression.AsSpan(cursor + selectionLength));
        function.CursorPosition = cursor + token.Length;
        function.SelectionLength = 0;
    }

    private void ApplyTraceCandidate(TraceCandidate nearest)
    {
        ActiveTraceSeriesIndex = nearest.Index;
        TraceExpression = nearest.Series.Expression;
        TraceColor = nearest.Series.Color;
        TraceScreenX = nearest.Point.X;
        TraceScreenY = nearest.Point.Y;
        traceWorldX = nearest.Sample.X;
        TraceXText = FormatXForDisplay(nearest.Sample.X);
        IsTraceVisible = nearest.IsVisible;
        TraceText = string.Format(CultureInfo.InvariantCulture, "{0}  x={1}, y={2:G6}", TraceExpression, FormatXForDisplay(nearest.Sample.X), nearest.Sample.Y);
        UpdateTraceButtonState();
    }

    private void RefreshTraceAfterReplot()
    {
        if (traceWorldX is null)
        {
            return;
        }

        int? lockedIndex = ActiveTraceSeriesIndex >= 0 ? ActiveTraceSeriesIndex : PinnedTraceSeriesIndex >= 0 ? PinnedTraceSeriesIndex : null;
        var candidate = CreateTraceCandidateAtWorldX(traceWorldX.Value, lockedIndex);
        if (candidate is not null && candidate.IsVisible)
        {
            ApplyTraceCandidate(candidate);
            return;
        }

        SetTraceX((Viewport.XMin + Viewport.XMax) / 2m, lockedIndex);
    }

    private void RefreshTraceAfterResize()
    {
        if (traceWorldX is null)
        {
            return;
        }

        var candidate = CreateTraceCandidateAtWorldX(traceWorldX.Value, GetLockedTraceSeriesIndex());
        if (candidate is null)
        {
            ClearTrace();
            return;
        }

        ApplyTraceCandidate(candidate);
    }

    private void StepTrace(decimal direction)
    {
        if (!decimal.TryParse(TraceXText, NumberStyles.Float, CultureInfo.InvariantCulture, out var current))
        {
            current = traceWorldX ?? ((Viewport.XMin + Viewport.XMax) / 2m);
        }

        if (!decimal.TryParse(StepText, NumberStyles.Float, CultureInfo.InvariantCulture, out var step) || step <= 0m)
        {
            step = (Viewport.XMax - Viewport.XMin) / 100m;
        }

        SetTraceX(current + (direction * step));
    }

    private void SetTraceX(decimal x, int? forcedSeriesIndex = null)
    {
        traceWorldX = x;
        TraceXText = FormatXForDisplay(x);
        var candidate = CreateTraceCandidateAtWorldX(x, forcedSeriesIndex ?? GetLockedTraceSeriesIndex());
        if (candidate is null)
        {
            ClearTrace();
            return;
        }

        ApplyTraceCandidate(candidate);
    }

    private void SetTraceXInsideViewportForSeries(int seriesIndex)
    {
        var currentX = traceWorldX ?? ((Viewport.XMin + Viewport.XMax) / 2m);
        var currentCandidate = CreateTraceCandidateAtWorldX(currentX, seriesIndex);
        if (currentCandidate is not null && currentCandidate.IsVisible)
        {
            ApplyTraceCandidate(currentCandidate);
            return;
        }

        var centerX = (Viewport.XMin + Viewport.XMax) / 2m;
        var centerCandidate = CreateTraceCandidateAtWorldX(centerX, seriesIndex);
        if (centerCandidate is not null && centerCandidate.IsVisible)
        {
            ApplyTraceCandidate(centerCandidate);
            return;
        }

        var visibleCandidate = FindVisibleTraceCandidate(seriesIndex, centerX);
        if (visibleCandidate is not null)
        {
            ApplyTraceCandidate(visibleCandidate);
            return;
        }

        traceWorldX = centerX;
        TraceXText = FormatXForDisplay(centerX);
        ActiveTraceSeriesIndex = seriesIndex;
        IsTraceVisible = false;
        TraceText = string.Empty;
        UpdateTraceButtonState();
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    private TraceCandidate? FindVisibleTraceCandidate(int seriesIndex, decimal centerX)
    {
        var width = Viewport.XMax - Viewport.XMin;
        if (width <= 0m)
        {
            return null;
        }

        TraceCandidate? nearest = null;
        var nearestDistance = decimal.MaxValue;
        const int samples = 120;
        for (var i = 0; i <= samples; i++)
        {
            var x = Viewport.XMin + (width * i / samples);
            var candidate = CreateTraceCandidateAtWorldX(x, seriesIndex);
            if (candidate is null || !candidate.IsVisible)
            {
                continue;
            }

            var distance = Math.Abs(x - centerX);
            if (distance < nearestDistance)
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private int? GetLockedTraceSeriesIndex()
    {
        if (PinnedTraceSeriesIndex >= 0)
        {
            return PinnedTraceSeriesIndex;
        }

        if (ActiveTraceSeriesIndex >= 0)
        {
            return ActiveTraceSeriesIndex;
        }

        return null;
    }

    private TraceCandidate? CreateTraceCandidateAtWorldX(decimal x, int? lockedSeriesIndex)
    {
        var seriesWithIndex = EnumerateTraceSeries()
            .Where(item => lockedSeriesIndex is null || item.OriginalIndex == lockedSeriesIndex.Value)
            .FirstOrDefault();
        if (seriesWithIndex is null)
        {
            return null;
        }

        var y = new ExpressionEvaluator().TryEvaluate(
            seriesWithIndex.Series.Expression,
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["x"] = x },
            AngleMode.Radians);
        if (y is null || Math.Abs(y.Value) >= 1_000_000_000m)
        {
            return null;
        }

        var point = Viewport.WorldToScreen(x, y.Value);
        var isOnScreen = x >= Viewport.XMin
            && x <= Viewport.XMax
            && y.Value >= Viewport.YMin
            && y.Value <= Viewport.YMax;

        return new TraceCandidate(
            seriesWithIndex.OriginalIndex,
            seriesWithIndex.Series,
            new GraphSample(x, y),
            point,
            0,
            isOnScreen);
    }

    private IEnumerable<TraceSeriesReference> EnumerateTraceSeries()
    {
        var seriesIndex = 0;
        for (var functionIndex = 0; functionIndex < Functions.Count && seriesIndex < Series.Count; functionIndex++)
        {
            var function = Functions[functionIndex];
            if (!function.IsEnabled || string.IsNullOrWhiteSpace(function.Expression))
            {
                continue;
            }

            yield return new TraceSeriesReference(functionIndex, Series[seriesIndex]);
            seriesIndex++;
        }
    }

    private void ClearTrace()
    {
        IsTraceVisible = false;
        ActiveTraceSeriesIndex = -1;
        TraceExpression = string.Empty;
        UpdateTraceButtonState();
    }

    private void UpdateTraceButtonState()
    {
        Trace1ButtonOpacity = GetTraceButtonOpacity(0);
        Trace2ButtonOpacity = GetTraceButtonOpacity(1);
        Trace3ButtonOpacity = GetTraceButtonOpacity(2);
        Trace4ButtonOpacity = GetTraceButtonOpacity(3);
        Trace1ButtonBackgroundColor = GetTraceButtonBackgroundColor(0);
        Trace2ButtonBackgroundColor = GetTraceButtonBackgroundColor(1);
        Trace3ButtonBackgroundColor = GetTraceButtonBackgroundColor(2);
        Trace4ButtonBackgroundColor = GetTraceButtonBackgroundColor(3);
        Trace1ButtonTextColor = GetTraceButtonTextColor(0);
        Trace2ButtonTextColor = GetTraceButtonTextColor(1);
        Trace3ButtonTextColor = GetTraceButtonTextColor(2);
        Trace4ButtonTextColor = GetTraceButtonTextColor(3);
    }

    private double GetTraceButtonOpacity(int index)
    {
        if (!IsTraceFunctionAvailable(index))
        {
            return DisabledTraceButtonOpacity;
        }

        if (ActiveTraceSeriesIndex == index)
        {
            return ActiveTraceButtonOpacity;
        }

        return ActiveTraceButtonOpacity;
    }

    private string GetTraceButtonBackgroundColor(int index)
    {
        return IsTraceFilled(index) ? Functions[index].Color : TransparentButtonBackground;
    }

    private string GetTraceButtonTextColor(int index)
    {
        return IsTraceFilled(index) ? SelectedTraceTextColor : GetTraceSeriesColor(index);
    }

    private bool IsTraceFilled(int index)
    {
        return IsTraceFunctionAvailable(index)
            && ActiveTraceSeriesIndex == index
            && IsTraceOverlayEnabled;
    }

    private string GetTraceSeriesColor(int index)
    {
        return index >= 0 && index < Functions.Count && !string.IsNullOrWhiteSpace(Functions[index].Color)
            ? Functions[index].Color
            : DefaultSeriesColors[Math.Clamp(index, 0, DefaultSeriesColors.Length - 1)].ToArgbHex(includeAlpha: false);
    }

    private bool IsTraceFunctionAvailable(int index)
    {
        return index >= 0
            && index < Functions.Count
            && Functions[index].IsEnabled
            && !string.IsNullOrWhiteSpace(Functions[index].Expression);
    }

    partial void OnIsTraceOverlayEnabledChanged(bool value)
    {
        UpdateTraceButtonState();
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

    private void ApplyViewportTextWithoutAutoPlot()
    {
        suppressAutoPlot = true;
        try
        {
            ApplyViewportText();
        }
        finally
        {
            suppressAutoPlot = false;
        }
    }

    private void AutoPlotFromInput()
    {
        if (!suppressAutoPlot)
        {
            PlotCore(resetTraceToCenter: false);
        }
    }

    partial void OnXMinTextChanged(string value) => AutoPlotFromInput();

    partial void OnXMaxTextChanged(string value) => AutoPlotFromInput();

    partial void OnYMinTextChanged(string value) => AutoPlotFromInput();

    partial void OnYMaxTextChanged(string value) => AutoPlotFromInput();

    partial void OnStepTextChanged(string value) => AutoPlotFromInput();

    public string FormatXAxisTick(decimal x)
    {
        return FormatXForDisplay(x);
    }

    private decimal DisplayXToWorldX(decimal x)
    {
        return AngleMode == AngleMode.Degrees
            ? x * (decimal)Math.PI / 180m
            : x;
    }

    private string FormatXForDisplay(decimal x)
    {
        var value = AngleMode == AngleMode.Degrees
            ? x * 180m / (decimal)Math.PI
            : x;
        return value.ToString("G6", CultureInfo.InvariantCulture);
    }

    private void UpdateZoomButtonState()
    {
        ZoomXyButtonBackgroundColor = ZoomAxisMode == GraphZoomAxisMode.XY ? SelectedZoomButtonBackground : TransparentButtonBackground;
        ZoomXButtonBackgroundColor = ZoomAxisMode == GraphZoomAxisMode.X ? SelectedZoomButtonBackground : TransparentButtonBackground;
        ZoomYButtonBackgroundColor = ZoomAxisMode == GraphZoomAxisMode.Y ? SelectedZoomButtonBackground : TransparentButtonBackground;
        ZoomXyButtonTextColor = ZoomAxisMode == GraphZoomAxisMode.XY ? SelectedZoomButtonTextColor : SelectedZoomButtonBackground;
        ZoomXButtonTextColor = ZoomAxisMode == GraphZoomAxisMode.X ? SelectedZoomButtonTextColor : SelectedZoomButtonBackground;
        ZoomYButtonTextColor = ZoomAxisMode == GraphZoomAxisMode.Y ? SelectedZoomButtonTextColor : SelectedZoomButtonBackground;
    }
}

public enum GraphZoomAxisMode
{
    XY,
    X,
    Y
}

public sealed partial class GraphFunctionInput(string expression, string color, bool isEnabled) : ObservableObject
{
    [ObservableProperty]
    private string expression = expression;

    [ObservableProperty]
    private string color = color;

    [ObservableProperty]
    private bool isEnabled = isEnabled;

    [ObservableProperty]
    private int cursorPosition = expression.Length;

    [ObservableProperty]
    private int selectionLength;
}

public sealed record GraphPoint(double X, double Y);

internal sealed record TraceCandidate(int Index, GraphSeries Series, GraphSample Sample, ScreenPoint Point, double Distance, bool IsVisible);

internal sealed record TraceSeriesReference(int OriginalIndex, GraphSeries Series);
