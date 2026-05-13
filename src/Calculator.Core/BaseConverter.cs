namespace Calculator.Core;

public enum NumberBase
{
    Binary = 2,
    Octal = 8,
    Decimal = 10,
    Hexadecimal = 16
}

public static class BaseConverter
{
    public static string Convert(string value, NumberBase fromBase, NumberBase toBase)
    {
        var number = Parse(value, fromBase);
        return Format(number, toBase);
    }

    public static long Parse(string value, NumberBase numberBase)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("A value is required.");
        }

        try
        {
            return System.Convert.ToInt64(value.Trim(), (int)numberBase);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException("Invalid number base.", exception);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("The value contains invalid digits for the selected base.", exception);
        }
        catch (OverflowException exception)
        {
            throw new InvalidOperationException("The value is too large to convert.", exception);
        }
    }

    public static string Format(long value, NumberBase numberBase)
    {
        return System.Convert.ToString(value, (int)numberBase).ToUpperInvariant();
    }
}
