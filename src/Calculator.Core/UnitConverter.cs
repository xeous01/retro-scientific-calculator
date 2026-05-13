namespace Calculator.Core;

public enum UnitCategory
{
    Length,
    Weight,
    Temperature,
    Area,
    Volume,
    Time,
    Speed,
    Data
}

public static class UnitConverter
{
    private static readonly Dictionary<UnitCategory, Dictionary<string, decimal>> LinearFactors = new()
    {
        [UnitCategory.Length] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m"] = 1m,
            ["cm"] = 0.01m,
            ["km"] = 1000m,
            ["in"] = 0.0254m,
            ["ft"] = 0.3048m,
            ["mi"] = 1609.344m
        },
        [UnitCategory.Weight] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["kg"] = 1m,
            ["g"] = 0.001m,
            ["lb"] = 0.45359237m,
            ["oz"] = 0.028349523125m
        },
        [UnitCategory.Area] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m2"] = 1m,
            ["cm2"] = 0.0001m,
            ["km2"] = 1000000m,
            ["ft2"] = 0.09290304m,
            ["acre"] = 4046.8564224m
        },
        [UnitCategory.Volume] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["l"] = 1m,
            ["ml"] = 0.001m,
            ["m3"] = 1000m,
            ["gal"] = 3.785411784m
        },
        [UnitCategory.Time] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["s"] = 1m,
            ["min"] = 60m,
            ["h"] = 3600m,
            ["day"] = 86400m
        },
        [UnitCategory.Speed] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m/s"] = 1m,
            ["km/h"] = 0.2777777777777777777777777778m,
            ["mph"] = 0.44704m,
            ["kn"] = 0.5144444444444444444444444444m
        },
        [UnitCategory.Data] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["B"] = 1m,
            ["KB"] = 1024m,
            ["MB"] = 1048576m,
            ["GB"] = 1073741824m,
            ["TB"] = 1099511627776m
        }
    };

    public static decimal Convert(decimal value, UnitCategory category, string fromUnit, string toUnit)
    {
        if (category == UnitCategory.Temperature)
        {
            return ConvertTemperature(value, fromUnit, toUnit);
        }

        if (!LinearFactors.TryGetValue(category, out var units)
            || !units.TryGetValue(fromUnit, out var fromFactor)
            || !units.TryGetValue(toUnit, out var toFactor))
        {
            throw new InvalidOperationException("Unsupported unit conversion.");
        }

        return value * fromFactor / toFactor;
    }

    public static IReadOnlyList<string> GetUnits(UnitCategory category)
    {
        return category == UnitCategory.Temperature
            ? ["C", "F", "K"]
            : LinearFactors[category].Keys.ToList();
    }

    private static decimal ConvertTemperature(decimal value, string fromUnit, string toUnit)
    {
        var celsius = fromUnit.ToUpperInvariant() switch
        {
            "C" => value,
            "F" => (value - 32m) * 5m / 9m,
            "K" => value - 273.15m,
            _ => throw new InvalidOperationException("Unsupported temperature unit.")
        };

        return toUnit.ToUpperInvariant() switch
        {
            "C" => celsius,
            "F" => celsius * 9m / 5m + 32m,
            "K" => celsius + 273.15m,
            _ => throw new InvalidOperationException("Unsupported temperature unit.")
        };
    }
}
