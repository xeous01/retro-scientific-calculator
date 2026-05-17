namespace Calculator.Core;

public static class ExpandedScientificFunctions
{
    public static decimal Asin(decimal value, AngleMode angleMode)
    {
        if (value is < -1m or > 1m)
        {
            throw new InvalidOperationException("asin requires a value between -1 and 1.");
        }

        return FromRadians(Math.Asin((double)value), angleMode);
    }

    public static decimal Acos(decimal value, AngleMode angleMode)
    {
        if (value is < -1m or > 1m)
        {
            throw new InvalidOperationException("acos requires a value between -1 and 1.");
        }

        return FromRadians(Math.Acos((double)value), angleMode);
    }

    public static decimal Atan(decimal value, AngleMode angleMode)
    {
        return FromRadians(Math.Atan((double)value), angleMode);
    }

    public static decimal Sinh(decimal value)
    {
        return (decimal)Math.Sinh((double)value);
    }

    public static decimal Cosh(decimal value)
    {
        return (decimal)Math.Cosh((double)value);
    }

    public static decimal Tanh(decimal value)
    {
        return (decimal)Math.Tanh((double)value);
    }

    public static decimal Asinh(decimal value)
    {
        return (decimal)Math.Asinh((double)value);
    }

    public static decimal Acosh(decimal value)
    {
        if (value < 1m)
        {
            throw new InvalidOperationException("acosh requires a value greater than or equal to 1.");
        }

        return (decimal)Math.Acosh((double)value);
    }

    public static decimal Atanh(decimal value)
    {
        if (value is <= -1m or >= 1m)
        {
            throw new InvalidOperationException("atanh requires a value between -1 and 1.");
        }

        return (decimal)Math.Atanh((double)value);
    }

    private static decimal FromRadians(double radians, AngleMode angleMode)
    {
        var value = angleMode switch
        {
            AngleMode.Degrees => radians * 180d / Math.PI,
            AngleMode.Gradians => radians * 200d / Math.PI,
            _ => radians
        };
        return (decimal)value;
    }
}
