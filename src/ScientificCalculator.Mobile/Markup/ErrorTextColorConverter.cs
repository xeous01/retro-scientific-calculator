using System.Globalization;

namespace ScientificCalculator.Mobile.Markup;

/// <summary>
/// Resolves the LCD result text color from an IsError boolean —
/// theme `DangerText` when true, theme `DisplayText` otherwise.
/// </summary>
public sealed class ErrorTextColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value is bool isError && isError ? "DangerText" : "DisplayText";
        if (Application.Current?.Resources is { } resources
            && resources.TryGetValue(key, out var resolved)
            && resolved is Color color)
        {
            return color;
        }

        return Colors.Black;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
