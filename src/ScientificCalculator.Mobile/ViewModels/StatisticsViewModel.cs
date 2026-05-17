using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public enum StatisticsMode
{
    OneVariable,
    TwoVariable,
    Regression
}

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
        Calculate();
    }

    [ObservableProperty]
    private string valuesText = "1, 2, 3, 4, 5";

    [ObservableProperty]
    private string pairsText = "1, 2\n2, 4\n3, 6";

    [ObservableProperty]
    private string regressionXText = string.Empty;

    [ObservableProperty]
    private string regressionYText = string.Empty;

    [ObservableProperty]
    private string errorText = string.Empty;

    [ObservableProperty]
    private StatisticsMode mode;

    public bool IsOneVariableMode => Mode == StatisticsMode.OneVariable;

    public bool IsTwoVariableMode => Mode == StatisticsMode.TwoVariable;

    public bool IsPairInputMode => Mode != StatisticsMode.OneVariable;

    public bool IsRegressionMode => Mode == StatisticsMode.Regression;

    public string InputLabel => IsOneVariableMode ? localize("Stats_ValuesLabel") : localize("Stats_PairsLabel");

    public string InputHelp => IsOneVariableMode ? localize("Stats_ValuesHelp") : localize("Stats_PairsHelp");

    public ObservableCollection<StatisticRow> PrimaryResults { get; } = [];

    public ObservableCollection<StatisticRow> DetailResults { get; } = [];

    public ObservableCollection<StatisticRow> Results { get; } = [];

    [RelayCommand]
    private void ShowOneVariable()
    {
        Mode = StatisticsMode.OneVariable;
        Calculate();
    }

    [RelayCommand]
    private void ShowTwoVariable()
    {
        Mode = StatisticsMode.TwoVariable;
        Calculate();
    }

    [RelayCommand]
    private void ShowRegression()
    {
        Mode = StatisticsMode.Regression;
        Calculate();
    }

    [RelayCommand]
    private void Calculate()
    {
        try
        {
            ErrorText = string.Empty;
            ClearResults();

            switch (Mode)
            {
                case StatisticsMode.TwoVariable:
                    AddBivariateResults(BivariateStatisticsEngine.Calculate(ParsePairs(PairsText)));
                    break;
                case StatisticsMode.Regression:
                    AddRegressionResults(LinearRegression.Calculate(ParsePairs(PairsText)));
                    break;
                default:
                    AddStatisticsResults(StatisticsEngine.Calculate(ParseValues(ValuesText)));
                    break;
            }
        }
        catch (InvalidOperationException)
        {
            ClearResults();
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

    partial void OnModeChanged(StatisticsMode value)
    {
        OnPropertyChanged(nameof(IsOneVariableMode));
        OnPropertyChanged(nameof(IsTwoVariableMode));
        OnPropertyChanged(nameof(IsPairInputMode));
        OnPropertyChanged(nameof(IsRegressionMode));
        OnPropertyChanged(nameof(InputLabel));
        OnPropertyChanged(nameof(InputHelp));
    }

    private void AddStatisticsResults(StatisticsResult result)
    {
        AddPrimary("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
        AddPrimary("Stats_Mean", Format(result.Mean));
        AddPrimary("Stats_Median", Format(result.Median));
        AddPrimary("Stats_SampleStdDev", Format(result.SampleStandardDeviation));
        AddPrimary("Stats_Min", Format(result.Min));
        AddPrimary("Stats_Max", Format(result.Max));

        AddDetail("Stats_Sum", Format(result.Sum));
        AddDetail("Stats_Variance", Format(result.Variance));
        AddDetail("Stats_StdDev", Format(result.StandardDeviation));
        AddDetail("Stats_SampleVariance", Format(result.SampleVariance));
        AddDetail("Stats_Q1", Format(result.Q1));
        AddDetail("Stats_Q3", Format(result.Q3));
        AddDetail("Stats_Iqr", Format(result.Iqr));
        AddDetail("Stats_Mode", result.Mode.Count == 0 ? localize("Stats_NoMode") : string.Join(", ", result.Mode.Select(Format)));
        AddDetail("Stats_Range", Format(result.Range));
        AddDetail("Stats_StandardError", Format(result.StandardError));
        AddDetail("Stats_Skewness", Format(result.Skewness));
        AddDetail("Stats_Kurtosis", Format(result.Kurtosis));
    }

    private void AddBivariateResults(BivariateStatisticsResult result)
    {
        AddPrimary("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
        AddPrimary("Stats_MeanX", Format(result.MeanX));
        AddPrimary("Stats_MeanY", Format(result.MeanY));
        AddPrimary("Stats_SampleStdDevX", Format(result.SampleStandardDeviationX));
        AddPrimary("Stats_SampleStdDevY", Format(result.SampleStandardDeviationY));
        AddPrimary("Stats_Covariance", Format(result.SampleCovariance));
        AddPrimary("Stats_PearsonR", Format(result.PearsonR));

        AddDetail("Stats_SumX", Format(result.SumX));
        AddDetail("Stats_SumY", Format(result.SumY));
        AddDetail("Stats_SumX2", Format(result.SumX2));
        AddDetail("Stats_SumY2", Format(result.SumY2));
        AddDetail("Stats_SumXY", Format(result.SumXY));
    }

    private void AddRegressionResults(LinearRegressionResult result)
    {
        AddPrimary("Stats_RegressionEquation", FormatEquation(result));
        AddPrimary("Stats_Slope", Format(result.Slope));
        AddPrimary("Stats_Intercept", Format(result.Intercept));
        AddPrimary("Stats_RSquared", result.HasCorrelation ? Format(result.RSquared) : localize("Stats_NotAvailable"));
        AddPrimary("Stats_PearsonR", result.HasCorrelation ? Format(result.PearsonR) : localize("Stats_NotAvailable"));

        AddDetail("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
        AddPredictionRows(result);
    }

    private void AddPredictionRows(LinearRegressionResult result)
    {
        if (TryParseOptionalDecimal(RegressionXText, out var x))
        {
            AddDetail("Stats_PredictY", Format(result.Slope * x + result.Intercept));
        }

        if (!TryParseOptionalDecimal(RegressionYText, out var y))
        {
            return;
        }

        AddDetail("Stats_PredictX", result.Slope == 0m
            ? localize("Stats_NotAvailable")
            : Format((y - result.Intercept) / result.Slope));
    }

    private void AddPrimary(string labelKey, string value)
    {
        Add(PrimaryResults, labelKey, value);
    }

    private void AddDetail(string labelKey, string value)
    {
        Add(DetailResults, labelKey, value);
    }

    private void Add(ObservableCollection<StatisticRow> target, string labelKey, string value)
    {
        var row = new StatisticRow(labelKey, localize(labelKey), value);
        target.Add(row);
        Results.Add(row);
    }

    private void ClearResults()
    {
        PrimaryResults.Clear();
        DetailResults.Clear();
        Results.Clear();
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

    private static bool TryParseOptionalDecimal(string? text, out decimal value)
    {
        value = 0m;
        return !string.IsNullOrWhiteSpace(text)
            && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }

    private string Format(decimal? value)
    {
        return value.HasValue ? Format(value.Value) : localize("Stats_NotAvailable");
    }

    private static string FormatEquation(LinearRegressionResult result)
    {
        if (result.Slope == 0m)
        {
            return $"y = {Format(result.Intercept)}";
        }

        var sign = result.Intercept < 0m ? "-" : "+";
        return $"y = {Format(result.Slope)}x {sign} {Format(Math.Abs(result.Intercept))}";
    }
}

public sealed record StatisticRow(string LabelKey, string Label, string Value)
{
    public string Description => $"{Label} {Value}";
}
