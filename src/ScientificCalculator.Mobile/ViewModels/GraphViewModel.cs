using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class GraphViewModel : ObservableObject
{
    [ObservableProperty]
    private string expressionText = "x";

    [ObservableProperty]
    private string xMinText = "-10";

    [ObservableProperty]
    private string xMaxText = "10";

    [ObservableProperty]
    private string stepText = "1";

    [ObservableProperty]
    private string errorText = string.Empty;

    public ObservableCollection<GraphPoint> Points { get; } = [];

    [RelayCommand]
    private void Plot()
    {
        Points.Clear();
        ErrorText = string.Empty;
        if (!double.TryParse(XMinText, NumberStyles.Float, CultureInfo.InvariantCulture, out var min)
            || !double.TryParse(XMaxText, NumberStyles.Float, CultureInfo.InvariantCulture, out var max)
            || !double.TryParse(StepText, NumberStyles.Float, CultureInfo.InvariantCulture, out var step)
            || max <= min
            || step <= 0)
        {
            ErrorText = "Error_Graph_Range";
            return;
        }

        try
        {
            for (var x = min; x <= max; x += step)
            {
                Points.Add(new GraphPoint(x, Evaluate(ExpressionText, x)));
            }
        }
        catch (InvalidOperationException)
        {
            Points.Clear();
            ErrorText = "Error_Graph_Expression";
        }
    }

    private static double Evaluate(string expression, double x)
    {
        var normalized = expression.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase).ToLowerInvariant();
        if (normalized is "x")
        {
            return x;
        }

        if (normalized.EndsWith("*x", StringComparison.Ordinal)
            && double.TryParse(normalized[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var coefficient))
        {
            return coefficient * x;
        }

        var plusIndex = normalized.LastIndexOf('+');
        if (plusIndex > 0
            && normalized[..plusIndex].EndsWith("*x", StringComparison.Ordinal)
            && double.TryParse(normalized[..(plusIndex - 2)], NumberStyles.Float, CultureInfo.InvariantCulture, out coefficient)
            && double.TryParse(normalized[(plusIndex + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var offset))
        {
            return coefficient * x + offset;
        }

        if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var constant))
        {
            return constant;
        }

        throw new InvalidOperationException("Unsupported expression.");
    }
}

public sealed record GraphPoint(double X, double Y);
