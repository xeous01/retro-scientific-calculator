using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class GraphViewModel : ObservableObject
{
    private readonly GraphSeriesGenerator generator;
    private readonly IGraphExportService? exportService;
    private readonly Func<string, string> localize;

    public GraphViewModel()
        : this(new GraphSeriesGenerator(), null, key => key)
    {
    }

    public GraphViewModel(GraphSeriesGenerator generator, IGraphExportService? exportService, Func<string, string> localize)
    {
        this.generator = generator;
        this.exportService = exportService;
        this.localize = localize;
        Functions =
        [
            new GraphFunctionInput("sin(x)", "#2F80ED", true),
            new GraphFunctionInput("cos(x)", "#27AE60", false),
            new GraphFunctionInput("tan(x)", "#EB5757", false),
            new GraphFunctionInput("x^2", "#9B51E0", false)
        ];
        Plot();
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
