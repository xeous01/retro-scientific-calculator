using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly Func<string, string> localize;
    private readonly IClipboardService? clipboard;

    public StatisticsViewModel()
        : this(key => key)
    {
    }

    public StatisticsViewModel(Func<string, string> localize, IClipboardService? clipboard = null)
    {
        this.localize = localize;
        this.clipboard = clipboard;
    }

    [ObservableProperty]
    private string valuesText = "1, 2, 3, 4, 5";

    [ObservableProperty]
    private string pairsText = "1, 1\n2, 2\n3, 3";

    [ObservableProperty]
    private string errorText = string.Empty;

    [ObservableProperty]
    private bool isTwoVariableMode;

    public ObservableCollection<StatisticRow> Results { get; } = [];

    [RelayCommand]
    private void ShowOneVariable()
    {
        IsTwoVariableMode = false;
        Calculate();
    }

    [RelayCommand]
    private void ShowTwoVariable()
    {
        IsTwoVariableMode = true;
        Calculate();
    }

    [RelayCommand]
    private void Calculate()
    {
        try
        {
            ErrorText = string.Empty;
            Results.Clear();
            if (IsTwoVariableMode)
            {
                AddRegressionResults(LinearRegression.Calculate(ParsePairs(PairsText)));
                return;
            }

            AddStatisticsResults(StatisticsEngine.Calculate(ParseValues(ValuesText)));
        }
        catch (InvalidOperationException)
        {
            Results.Clear();
            ErrorText = localize("Error_Stats_Input");
        }
    }

    [RelayCommand]
    private async Task CopyResultsAsync()
    {
        if (clipboard is null || Results.Count == 0)
        {
            return;
        }

        var text = string.Join(Environment.NewLine, Results.Select(row => $"{row.Label}: {row.Value}"));
        await clipboard.SetTextAsync(text);
    }

    private void AddStatisticsResults(StatisticsResult result)
    {
        Add("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
        Add("Stats_Sum", Format(result.Sum));
        Add("Stats_Mean", Format(result.Mean));
        Add("Stats_Median", Format(result.Median));
        Add("Stats_Q1", Format(result.Q1));
        Add("Stats_Q3", Format(result.Q3));
        Add("Stats_Iqr", Format(result.Iqr));
        Add("Stats_Mode", result.Mode.Count == 0 ? localize("Stats_NoMode") : string.Join(", ", result.Mode.Select(Format)));
        Add("Stats_Min", Format(result.Min));
        Add("Stats_Max", Format(result.Max));
        Add("Stats_Range", Format(result.Range));
        Add("Stats_Variance", Format(result.Variance));
        Add("Stats_StdDev", Format(result.StandardDeviation));
        Add("Stats_SampleVariance", Format(result.SampleVariance));
        Add("Stats_SampleStdDev", Format(result.SampleStandardDeviation));
        Add("Stats_StandardError", Format(result.StandardError));
        Add("Stats_Skewness", Format(result.Skewness));
        Add("Stats_Kurtosis", Format(result.Kurtosis));
    }

    private void AddRegressionResults(LinearRegressionResult result)
    {
        Add("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
        Add("Stats_Slope", Format(result.Slope));
        Add("Stats_Intercept", Format(result.Intercept));
        Add("Stats_RSquared", Format(result.RSquared));
        Add("Stats_PearsonR", Format(result.PearsonR));
    }

    private void Add(string labelKey, string value)
    {
        Results.Add(new StatisticRow(labelKey, localize(labelKey), value));
    }

    private static IReadOnlyList<decimal> ParseValues(string? text)
    {
        var values = (text ?? string.Empty)
            .Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(ParseDecimal)
            .ToList();

        if (values.Count == 0)
        {
            throw new InvalidOperationException("No values.");
        }

        return values;
    }

    private static IReadOnlyList<(decimal X, decimal Y)> ParsePairs(string? text)
    {
        var points = new List<(decimal X, decimal Y)>();
        foreach (var line in (text ?? string.Empty).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split([',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
            {
                throw new InvalidOperationException("Invalid pair.");
            }

            points.Add((ParseDecimal(parts[0]), ParseDecimal(parts[1])));
        }

        return points;
    }

    private static decimal ParseDecimal(string token)
    {
        if (!decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException("Invalid number.");
        }

        return value;
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }
}

public sealed record StatisticRow(string LabelKey, string Label, string Value)
{
    public string Description => $"{Label} {Value}";
}
