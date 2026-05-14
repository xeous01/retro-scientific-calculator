using System.Globalization;

namespace ScientificCalculator.Mobile.Services;

public interface IDisplayFormatter
{
    string FormatForDisplay(string value);

    double GetResultFontSize(string value);
}

public sealed class DisplayFormatter : IDisplayFormatter
{
    private const int ResultDisplayLimit = 24;

    public string FormatForDisplay(string value)
    {
        if (value == "Error")
        {
            return "Error";
        }

        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return FormatDecimalForDisplay(number);
        }

        return value.Length > ResultDisplayLimit ? value[..ResultDisplayLimit] : value;
    }

    public double GetResultFontSize(string value)
    {
        return value.Length switch
        {
            <= 8 => 38,
            <= 12 => 34,
            <= 16 => 30,
            <= 20 => 26,
            _ => 22
        };
    }

    private static string FormatDecimalForDisplay(decimal number)
    {
        var formatted = number.ToString("#,0.############################", CultureInfo.InvariantCulture);
        if (formatted.Length <= ResultDisplayLimit)
        {
            return formatted;
        }

        var decimalIndex = formatted.IndexOf('.');
        if (decimalIndex >= 0)
        {
            var availableFractionDigits = ResultDisplayLimit - decimalIndex - 1;
            if (availableFractionDigits <= 0)
            {
                return formatted[..Math.Min(decimalIndex, ResultDisplayLimit)];
            }

            return formatted[..(decimalIndex + 1 + availableFractionDigits)];
        }

        return formatted[..ResultDisplayLimit];
    }
}
