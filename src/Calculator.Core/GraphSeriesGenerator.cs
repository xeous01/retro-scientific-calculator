namespace Calculator.Core;

public sealed record GraphFunction(string Expression, bool IsEnabled = true, string Color = "#2F80ED");

public sealed record GraphSample(decimal X, decimal? Y);

public sealed record GraphSeries(string Expression, string Color, IReadOnlyList<GraphSample> Samples);

public sealed record GraphViewport(decimal XMin, decimal XMax, decimal YMin, decimal YMax, double Width, double Height)
{
    public ScreenPoint WorldToScreen(decimal x, decimal y)
    {
        var sx = (double)((x - XMin) / (XMax - XMin)) * Width;
        var sy = Height - ((double)((y - YMin) / (YMax - YMin)) * Height);
        return new ScreenPoint(sx, sy);
    }

    public GraphSample ScreenToWorld(double x, double y)
    {
        var wx = XMin + (decimal)(x / Width) * (XMax - XMin);
        var wy = YMin + (decimal)((Height - y) / Height) * (YMax - YMin);
        return new GraphSample(wx, wy);
    }

    public GraphViewport Pan(double dx, double dy)
    {
        var worldDx = (decimal)(dx / Width) * (XMax - XMin);
        var worldDy = (decimal)(dy / Height) * (YMax - YMin);
        return this with
        {
            XMin = XMin - worldDx,
            XMax = XMax - worldDx,
            YMin = YMin + worldDy,
            YMax = YMax + worldDy
        };
    }

    public GraphViewport Zoom(decimal scale, decimal centerX, decimal centerY)
    {
        return Zoom(scale, scale, centerX, centerY);
    }

    public GraphViewport Zoom(decimal scaleX, decimal scaleY, decimal centerX, decimal centerY)
    {
        if (scaleX <= 0m || scaleY <= 0m)
        {
            throw new InvalidOperationException("Scale must be positive.");
        }

        var xHalf = (XMax - XMin) / 2m / scaleX;
        var yHalf = (YMax - YMin) / 2m / scaleY;
        return this with
        {
            XMin = centerX - xHalf,
            XMax = centerX + xHalf,
            YMin = centerY - yHalf,
            YMax = centerY + yHalf
        };
    }
}

public sealed record ScreenPoint(double X, double Y);

public sealed class GraphSeriesGenerator(IExpressionEvaluator? evaluator = null)
{
    private readonly IExpressionEvaluator evaluator = evaluator ?? new ExpressionEvaluator();

    public IReadOnlyList<GraphSeries> Generate(
        IEnumerable<GraphFunction> functions,
        decimal xMin,
        decimal xMax,
        decimal step,
        AngleMode angleMode = AngleMode.Radians)
    {
        if (xMax <= xMin || step <= 0m)
        {
            throw new InvalidOperationException("Invalid graph range.");
        }

        return functions
            .Where(function => function.IsEnabled && !string.IsNullOrWhiteSpace(function.Expression))
            .Take(4)
            .Select(function => new GraphSeries(function.Expression, function.Color, GenerateSamples(function, xMin, xMax, step, angleMode)))
            .ToList();
    }

    private IReadOnlyList<GraphSample> GenerateSamples(GraphFunction function, decimal xMin, decimal xMax, decimal step, AngleMode angleMode)
    {
        var samples = new List<GraphSample>();
        var guard = 0;
        for (var x = xMin; x <= xMax && guard < 5000; x += step, guard++)
        {
            var y = evaluator.TryEvaluate(
                function.Expression,
                new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["x"] = x },
                angleMode);

            samples.Add(new GraphSample(x, IsDrawable(y) ? y : null));
        }

        return samples;
    }

    private static bool IsDrawable(decimal? value)
    {
        if (value is null)
        {
            return false;
        }

        return Math.Abs(value.Value) < 1_000_000_000m;
    }
}
