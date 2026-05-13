using Calculator.Core;
using System.Globalization;

namespace ScientificCalculator.Mobile.Pages;

public partial class StatisticsPage : ContentPage
{
    public StatisticsPage()
    {
        InitializeComponent();
    }

    private async void Calculate_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var values = ParseValues(ValuesEditor.Text);
            var result = StatisticsEngine.Calculate(values);
            RenderResult(result);
        }
        catch (InvalidOperationException exception)
        {
            await DisplayAlert("Statistics", exception.Message, "OK");
        }
    }

    private static IReadOnlyList<decimal> ParseValues(string? text)
    {
        var values = (text ?? string.Empty)
            .Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(token =>
            {
                if (!decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    throw new InvalidOperationException($"Invalid number: {token}");
                }

                return value;
            })
            .ToList();

        if (values.Count == 0)
        {
            throw new InvalidOperationException("Enter at least one number.");
        }

        return values;
    }

    private void RenderResult(StatisticsResult result)
    {
        ResultGrid.Children.Clear();
        AddRow(0, "Count", result.Count.ToString(CultureInfo.InvariantCulture));
        AddRow(1, "Sum", Format(result.Sum));
        AddRow(2, "Mean", Format(result.Mean));
        AddRow(3, "Median", Format(result.Median));
        AddRow(4, "Min", Format(result.Min));
        AddRow(5, "Max", Format(result.Max));
        AddRow(6, "Variance", Format(result.Variance));
        AddRow(7, "Std dev", Format(result.StandardDeviation));
    }

    private void AddRow(int row, string label, string value)
    {
        ResultGrid.Add(new Label
        {
            Text = label,
            TextColor = Color.FromArgb("#4A4E43"),
            FontFamily = "OpenSansSemibold"
        }, 0, row);

        ResultGrid.Add(new Label
        {
            Text = value,
            TextColor = Color.FromArgb("#2E332C"),
            FontFamily = "monospace",
            HorizontalTextAlignment = TextAlignment.End
        }, 1, row);
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }
}
