using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly Func<string, string> localize;

    public StatisticsViewModel()
        : this(key => key)
    {
    }

    public StatisticsViewModel(Func<string, string> localize)
    {
        this.localize = localize;
    }

    [ObservableProperty]
    private string valuesText = "1, 2, 3, 4, 5";

    [ObservableProperty]
    private string errorText = string.Empty;

    public ObservableCollection<StatisticRow> Results { get; } = [];

    [RelayCommand]
    private void Calculate()
    {
        try
        {
            ErrorText = string.Empty;
            var result = StatisticsEngine.Calculate(ParseValues(ValuesText));
            Results.Clear();
            Add("Stats_Count", result.Count.ToString(CultureInfo.InvariantCulture));
            Add("Stats_Sum", Format(result.Sum));
            Add("Stats_Mean", Format(result.Mean));
            Add("Stats_Median", Format(result.Median));
            Add("Stats_Min", Format(result.Min));
            Add("Stats_Max", Format(result.Max));
            Add("Stats_Variance", Format(result.Variance));
            Add("Stats_StdDev", Format(result.StandardDeviation));
        }
        catch (InvalidOperationException)
        {
            Results.Clear();
            ErrorText = "Error_Stats_Input";
        }
    }

    private void Add(string labelKey, string value)
    {
        Results.Add(new StatisticRow(labelKey, localize(labelKey), value));
    }

    private static IReadOnlyList<decimal> ParseValues(string? text)
    {
        var values = (text ?? string.Empty)
            .Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(token =>
            {
                if (!decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    throw new InvalidOperationException("Invalid number.");
                }

                return value;
            })
            .ToList();

        if (values.Count == 0)
        {
            throw new InvalidOperationException("No values.");
        }

        return values;
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }
}

public sealed record StatisticRow(string LabelKey, string Label, string Value);
