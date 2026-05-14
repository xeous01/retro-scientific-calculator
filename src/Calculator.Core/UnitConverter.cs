using System.Collections.ObjectModel;

namespace Calculator.Core;

public sealed record UnitDefinition(string Code, string LabelKey);

public static class UnitConverter
{
    private static readonly Dictionary<UnitCategory, IReadOnlyList<UnitDefinition>> Definitions = new()
    {
        [UnitCategory.Length] =
        [
            new("m", "Unit_Length_Meter"),
            new("cm", "Unit_Length_Centimeter"),
            new("mm", "Unit_Length_Millimeter"),
            new("km", "Unit_Length_Kilometer"),
            new("um", "Unit_Length_Micrometer"),
            new("nm", "Unit_Length_Nanometer"),
            new("in", "Unit_Length_Inch"),
            new("ft", "Unit_Length_Foot"),
            new("yd", "Unit_Length_Yard"),
            new("mi", "Unit_Length_Mile"),
            new("nmi", "Unit_Length_NauticalMile"),
            new("angstrom", "Unit_Length_Angstrom")
        ],
        [UnitCategory.Weight] =
        [
            new("kg", "Unit_Weight_Kilogram"),
            new("g", "Unit_Weight_Gram"),
            new("mg", "Unit_Weight_Milligram"),
            new("t", "Unit_Weight_Tonne"),
            new("lb", "Unit_Weight_Pound"),
            new("oz", "Unit_Weight_Ounce"),
            new("ct", "Unit_Weight_Carat"),
            new("gr", "Unit_Weight_Grain")
        ],
        [UnitCategory.Temperature] =
        [
            new("C", "Unit_Temperature_Celsius"),
            new("F", "Unit_Temperature_Fahrenheit"),
            new("K", "Unit_Temperature_Kelvin"),
            new("R", "Unit_Temperature_Rankine")
        ],
        [UnitCategory.Area] =
        [
            new("m2", "Unit_Area_SquareMeter"),
            new("cm2", "Unit_Area_SquareCentimeter"),
            new("km2", "Unit_Area_SquareKilometer"),
            new("ha", "Unit_Area_Hectare"),
            new("ft2", "Unit_Area_SquareFoot"),
            new("acre", "Unit_Area_Acre"),
            new("mi2", "Unit_Area_SquareMile"),
            new("pyeong", "Unit_Area_Pyeong")
        ],
        [UnitCategory.Volume] =
        [
            new("L", "Unit_Volume_Liter"),
            new("mL", "Unit_Volume_Milliliter"),
            new("m3", "Unit_Volume_CubicMeter"),
            new("cm3", "Unit_Volume_CubicCentimeter"),
            new("gal_us", "Unit_Volume_GallonUs"),
            new("gal_uk", "Unit_Volume_GallonUk"),
            new("fl_oz", "Unit_Volume_FluidOunce"),
            new("pt", "Unit_Volume_Pint"),
            new("qt", "Unit_Volume_Quart"),
            new("cup", "Unit_Volume_Cup"),
            new("tbsp", "Unit_Volume_Tablespoon"),
            new("tsp", "Unit_Volume_Teaspoon")
        ],
        [UnitCategory.Time] =
        [
            new("ns", "Unit_Time_Nanosecond"),
            new("us", "Unit_Time_Microsecond"),
            new("ms", "Unit_Time_Millisecond"),
            new("s", "Unit_Time_Second"),
            new("min", "Unit_Time_Minute"),
            new("h", "Unit_Time_Hour"),
            new("day", "Unit_Time_Day"),
            new("week", "Unit_Time_Week"),
            new("month", "Unit_Time_Month"),
            new("year", "Unit_Time_Year")
        ],
        [UnitCategory.Speed] =
        [
            new("m/s", "Unit_Speed_MeterPerSecond"),
            new("km/h", "Unit_Speed_KilometerPerHour"),
            new("mph", "Unit_Speed_MilePerHour"),
            new("kn", "Unit_Speed_Knot"),
            new("ft/s", "Unit_Speed_FootPerSecond"),
            new("mach", "Unit_Speed_Mach")
        ],
        [UnitCategory.Data] =
        [
            new("B", "Unit_Data_Byte"),
            new("bit", "Unit_Data_Bit"),
            new("kB", "Unit_Data_Kilobyte"),
            new("MB", "Unit_Data_Megabyte"),
            new("GB", "Unit_Data_Gigabyte"),
            new("TB", "Unit_Data_Terabyte"),
            new("PB", "Unit_Data_Petabyte"),
            new("KiB", "Unit_Data_Kibibyte"),
            new("MiB", "Unit_Data_Mebibyte"),
            new("GiB", "Unit_Data_Gibibyte"),
            new("TiB", "Unit_Data_Tebibyte"),
            new("PiB", "Unit_Data_Pebibyte")
        ],
        [UnitCategory.Pressure] =
        [
            new("Pa", "Unit_Pressure_Pascal"),
            new("kPa", "Unit_Pressure_Kilopascal"),
            new("bar", "Unit_Pressure_Bar"),
            new("atm", "Unit_Pressure_Atmosphere"),
            new("psi", "Unit_Pressure_Psi"),
            new("mmHg", "Unit_Pressure_MillimeterMercury")
        ],
        [UnitCategory.Energy] =
        [
            new("J", "Unit_Energy_Joule"),
            new("kJ", "Unit_Energy_Kilojoule"),
            new("cal", "Unit_Energy_Calorie"),
            new("kcal", "Unit_Energy_Kilocalorie"),
            new("kWh", "Unit_Energy_KilowattHour"),
            new("BTU", "Unit_Energy_Btu")
        ],
        [UnitCategory.Frequency] =
        [
            new("Hz", "Unit_Frequency_Hertz"),
            new("kHz", "Unit_Frequency_Kilohertz"),
            new("MHz", "Unit_Frequency_Megahertz"),
            new("GHz", "Unit_Frequency_Gigahertz")
        ],
        [UnitCategory.Angle] =
        [
            new("deg", "Unit_Angle_Degree"),
            new("rad", "Unit_Angle_Radian"),
            new("grad", "Unit_Angle_Gradian"),
            new("turn", "Unit_Angle_Turn")
        ]
    };

    private static readonly Dictionary<UnitCategory, Dictionary<string, decimal>> LinearFactors = new()
    {
        [UnitCategory.Length] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m"] = 1m,
            ["cm"] = 0.01m,
            ["mm"] = 0.001m,
            ["km"] = 1000m,
            ["um"] = 0.000001m,
            ["nm"] = 0.000000001m,
            ["in"] = 0.0254m,
            ["ft"] = 0.3048m,
            ["yd"] = 0.9144m,
            ["mi"] = 1609.344m,
            ["nmi"] = 1852m,
            ["angstrom"] = 0.0000000001m
        },
        [UnitCategory.Weight] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["kg"] = 1m,
            ["g"] = 0.001m,
            ["mg"] = 0.000001m,
            ["t"] = 1000m,
            ["lb"] = 0.45359237m,
            ["oz"] = 0.028349523125m,
            ["ct"] = 0.0002m,
            ["gr"] = 0.00006479891m
        },
        [UnitCategory.Area] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m2"] = 1m,
            ["cm2"] = 0.0001m,
            ["km2"] = 1000000m,
            ["ha"] = 10000m,
            ["ft2"] = 0.09290304m,
            ["acre"] = 4046.8564224m,
            ["mi2"] = 2589988.110336m,
            ["pyeong"] = 3.3057851239669421487603305785m
        },
        [UnitCategory.Volume] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["L"] = 1m,
            ["mL"] = 0.001m,
            ["m3"] = 1000m,
            ["cm3"] = 0.001m,
            ["gal_us"] = 3.785411784m,
            ["gal_uk"] = 4.54609m,
            ["fl_oz"] = 0.0295735295625m,
            ["pt"] = 0.473176473m,
            ["qt"] = 0.946352946m,
            ["cup"] = 0.2365882365m,
            ["tbsp"] = 0.01478676478125m,
            ["tsp"] = 0.00492892159375m
        },
        [UnitCategory.Time] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ns"] = 0.000000001m,
            ["us"] = 0.000001m,
            ["ms"] = 0.001m,
            ["s"] = 1m,
            ["min"] = 60m,
            ["h"] = 3600m,
            ["day"] = 86400m,
            ["week"] = 604800m,
            ["month"] = 2592000m,
            ["year"] = 31557600m
        },
        [UnitCategory.Speed] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["m/s"] = 1m,
            ["km/h"] = 0.2777777777777777777777777778m,
            ["mph"] = 0.44704m,
            ["kn"] = 0.5144444444444444444444444444m,
            ["ft/s"] = 0.3048m,
            ["mach"] = 340.29m
        },
        [UnitCategory.Data] = new(StringComparer.Ordinal)
        {
            ["B"] = 1m,
            ["bit"] = 0.125m,
            ["kB"] = 1000m,
            ["MB"] = 1000000m,
            ["GB"] = 1000000000m,
            ["TB"] = 1000000000000m,
            ["PB"] = 1000000000000000m,
            ["KiB"] = 1024m,
            ["MiB"] = 1048576m,
            ["GiB"] = 1073741824m,
            ["TiB"] = 1099511627776m,
            ["PiB"] = 1125899906842624m
        },
        [UnitCategory.Pressure] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Pa"] = 1m,
            ["kPa"] = 1000m,
            ["bar"] = 100000m,
            ["atm"] = 101325m,
            ["psi"] = 6894.7572931683613367m,
            ["mmHg"] = 133.322387415m
        },
        [UnitCategory.Energy] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["J"] = 1m,
            ["kJ"] = 1000m,
            ["cal"] = 4.184m,
            ["kcal"] = 4184m,
            ["kWh"] = 3600000m,
            ["BTU"] = 1055.05585262m
        },
        [UnitCategory.Frequency] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Hz"] = 1m,
            ["kHz"] = 1000m,
            ["MHz"] = 1000000m,
            ["GHz"] = 1000000000m
        },
        [UnitCategory.Angle] = new(StringComparer.OrdinalIgnoreCase)
        {
            ["deg"] = 1m,
            ["rad"] = 57.295779513082320876798154814m,
            ["grad"] = 0.9m,
            ["turn"] = 360m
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
        return Definitions[category].Select(unit => unit.Code).ToList();
    }

    public static IReadOnlyList<UnitDefinition> GetUnitDefinitions(UnitCategory category)
    {
        return Definitions[category];
    }

    public static IReadOnlyDictionary<UnitCategory, IReadOnlyList<UnitDefinition>> GetAllUnitDefinitions()
    {
        return new ReadOnlyDictionary<UnitCategory, IReadOnlyList<UnitDefinition>>(Definitions);
    }

    private static decimal ConvertTemperature(decimal value, string fromUnit, string toUnit)
    {
        var celsius = fromUnit.ToUpperInvariant() switch
        {
            "C" => value,
            "F" => (value - 32m) * 5m / 9m,
            "K" => value - 273.15m,
            "R" => (value - 491.67m) * 5m / 9m,
            _ => throw new InvalidOperationException("Unsupported temperature unit.")
        };

        return toUnit.ToUpperInvariant() switch
        {
            "C" => celsius,
            "F" => celsius * 9m / 5m + 32m,
            "K" => celsius + 273.15m,
            "R" => (celsius + 273.15m) * 9m / 5m,
            _ => throw new InvalidOperationException("Unsupported temperature unit.")
        };
    }
}
