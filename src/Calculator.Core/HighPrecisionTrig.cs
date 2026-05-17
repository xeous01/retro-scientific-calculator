namespace Calculator.Core;

public static class HighPrecisionTrig
{
    public static decimal Sin(decimal value, AngleMode angleMode)
    {
        if (angleMode == AngleMode.Degrees && TrySpecialDegreeSin(value, out var special))
        {
            return special;
        }

        return (decimal)Math.Sin(ToRadians(value, angleMode));
    }

    public static decimal Cos(decimal value, AngleMode angleMode)
    {
        if (angleMode == AngleMode.Degrees && TrySpecialDegreeCos(value, out var special))
        {
            return special;
        }

        return (decimal)Math.Cos(ToRadians(value, angleMode));
    }

    public static decimal Tan(decimal value, AngleMode angleMode)
    {
        if (angleMode == AngleMode.Degrees && TrySpecialDegreeTan(value, out var special))
        {
            return special;
        }

        return (decimal)Math.Tan(ToRadians(value, angleMode));
    }

    private static double ToRadians(decimal value, AngleMode angleMode)
    {
        return angleMode switch
        {
            AngleMode.Degrees => (double)value * Math.PI / 180d,
            AngleMode.Gradians => (double)value * Math.PI / 200d,
            _ => (double)value
        };
    }

    private static bool TrySpecialDegreeSin(decimal value, out decimal result)
    {
        return TryLookup(NormalizeDegrees(value), new Dictionary<decimal, decimal>
        {
            [0m] = 0m,
            [30m] = 0.5m,
            [45m] = SqrtHalf(),
            [60m] = SqrtThreeHalf(),
            [90m] = 1m,
            [120m] = SqrtThreeHalf(),
            [135m] = SqrtHalf(),
            [150m] = 0.5m,
            [180m] = 0m,
            [210m] = -0.5m,
            [225m] = -SqrtHalf(),
            [240m] = -SqrtThreeHalf(),
            [270m] = -1m,
            [300m] = -SqrtThreeHalf(),
            [315m] = -SqrtHalf(),
            [330m] = -0.5m
        }, out result);
    }

    private static bool TrySpecialDegreeCos(decimal value, out decimal result)
    {
        return TryLookup(NormalizeDegrees(value), new Dictionary<decimal, decimal>
        {
            [0m] = 1m,
            [30m] = SqrtThreeHalf(),
            [45m] = SqrtHalf(),
            [60m] = 0.5m,
            [90m] = 0m,
            [120m] = -0.5m,
            [135m] = -SqrtHalf(),
            [150m] = -SqrtThreeHalf(),
            [180m] = -1m,
            [210m] = -SqrtThreeHalf(),
            [225m] = -SqrtHalf(),
            [240m] = -0.5m,
            [270m] = 0m,
            [300m] = 0.5m,
            [315m] = SqrtHalf(),
            [330m] = SqrtThreeHalf()
        }, out result);
    }

    private static bool TrySpecialDegreeTan(decimal value, out decimal result)
    {
        var normalized = NormalizeDegrees(value);
        if (normalized is 90m or 270m)
        {
            throw new InvalidOperationException("tan is undefined for this angle.");
        }

        return TryLookup(normalized, new Dictionary<decimal, decimal>
        {
            [0m] = 0m,
            [30m] = OneOverSqrtThree(),
            [45m] = 1m,
            [60m] = SqrtThree(),
            [120m] = -SqrtThree(),
            [135m] = -1m,
            [150m] = -OneOverSqrtThree(),
            [180m] = 0m,
            [210m] = OneOverSqrtThree(),
            [225m] = 1m,
            [240m] = SqrtThree(),
            [300m] = -SqrtThree(),
            [315m] = -1m,
            [330m] = -OneOverSqrtThree()
        }, out result);
    }

    private static bool TryLookup(decimal normalized, IReadOnlyDictionary<decimal, decimal> values, out decimal result)
    {
        return values.TryGetValue(normalized, out result);
    }

    private static decimal NormalizeDegrees(decimal value)
    {
        var normalized = value % 360m;
        return normalized < 0m ? normalized + 360m : normalized;
    }

    private static decimal SqrtHalf() => 0.707106781187m;

    private static decimal SqrtThreeHalf() => 0.866025403784m;

    private static decimal SqrtThree() => 1.73205080757m;

    private static decimal OneOverSqrtThree() => 0.57735026919m;
}
