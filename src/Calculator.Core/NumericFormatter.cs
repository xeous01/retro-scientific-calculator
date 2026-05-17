using System.Globalization;

namespace Calculator.Core;

public static class NumericFormatter
{
    public const int DefaultSignificantDigits = 10;
    private const decimal SmallThreshold = 1e-4m;
    private const decimal LargeThreshold = 1e10m;

    public static string Format(decimal value, int significantDigits = DefaultSignificantDigits)
    {
        if (value == 0m)
        {
            return "0";
        }

        var absolute = Math.Abs(value);
        if (absolute < SmallThreshold || absolute >= LargeThreshold)
        {
            return FormatScientific(value, significantDigits);
        }

        var integerDigits = absolute >= 1m ? (int)Math.Floor(Math.Log10((double)absolute)) + 1 : 0;
        var fractionalDigits = Math.Max(0, significantDigits - integerDigits);

        var rounded = Math.Round(value, fractionalDigits, MidpointRounding.AwayFromZero);
        var text = rounded.ToString($"F{fractionalDigits}", CultureInfo.InvariantCulture);

        return TrimTrailingZeros(text);
    }

    public static string Format(double value, int significantDigits = DefaultSignificantDigits)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        return Format((decimal)value, significantDigits);
    }

    private static string FormatScientific(decimal value, int significantDigits)
    {
        var format = $"G{significantDigits}";
        var asDouble = (double)value;
        return asDouble.ToString(format, CultureInfo.InvariantCulture)
            .Replace("E+0", "e", StringComparison.Ordinal)
            .Replace("E-0", "e-", StringComparison.Ordinal)
            .Replace("E+", "e", StringComparison.Ordinal)
            .Replace("E-", "e-", StringComparison.Ordinal)
            .Replace("E", "e", StringComparison.Ordinal);
    }

    private static string TrimTrailingZeros(string formatted)
    {
        if (!formatted.Contains('.', StringComparison.Ordinal))
        {
            return formatted;
        }

        var trimmed = formatted.TrimEnd('0').TrimEnd('.');
        return string.IsNullOrEmpty(trimmed) || trimmed == "-" ? "0" : trimmed;
    }
}
