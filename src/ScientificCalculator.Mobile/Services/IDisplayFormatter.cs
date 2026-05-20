using System.Globalization;

namespace ScientificCalculator.Mobile.Services;

public interface IDisplayFormatter
{
    string FormatForDisplay(string value);

    string FormatForDisplay(string value, bool isLandscape);

    double GetResultFontSize(string value);

    double GetResultFontSize(string value, bool isLandscape);
}

public sealed class DisplayFormatter : IDisplayFormatter
{
    public string FormatForDisplay(string value)
        => FormatForDisplay(value, isLandscape: false);

    public string FormatForDisplay(string value, bool isLandscape)
    {
        if (value == "Error")
        {
            return "Error";
        }

        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return FormatDecimalForDisplay(number);
        }

        if (TryFormatNumericText(value, out var formatted))
        {
            return formatted;
        }

        return value;
    }

    public double GetResultFontSize(string value) => GetResultFontSize(value, isLandscape: false);

    public double GetResultFontSize(string value, bool isLandscape)
    {
        if (isLandscape)
        {
            return 22;
        }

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
        return formatted.Contains('.', StringComparison.Ordinal)
            ? formatted.TrimEnd('0').TrimEnd('.')
            : formatted;
    }

    private static bool TryFormatNumericText(string value, out string formatted)
    {
        formatted = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        var sign = string.Empty;
        if (text[0] is '+' or '-' or '−')
        {
            sign = text[0].ToString();
            text = text[1..];
        }

        var decimalIndex = text.IndexOf('.');
        var integerPart = decimalIndex >= 0 ? text[..decimalIndex] : text;
        var fractionalPart = decimalIndex >= 0 ? text[(decimalIndex + 1)..] : string.Empty;
        if (integerPart.Length == 0 && fractionalPart.Length == 0)
        {
            return false;
        }

        if (!integerPart.All(char.IsDigit) || !fractionalPart.All(char.IsDigit))
        {
            return false;
        }

        integerPart = integerPart.Length == 0 ? "0" : GroupIntegerText(integerPart);
        formatted = decimalIndex >= 0
            ? $"{sign}{integerPart}.{fractionalPart}"
            : $"{sign}{integerPart}";
        return true;
    }

    private static string GroupIntegerText(string value)
    {
        var firstGroupLength = value.Length % 3;
        if (firstGroupLength == 0)
        {
            firstGroupLength = 3;
        }

        var groups = new List<string> { value[..firstGroupLength] };
        for (var index = firstGroupLength; index < value.Length; index += 3)
        {
            groups.Add(value.Substring(index, 3));
        }

        return string.Join(",", groups);
    }
}
