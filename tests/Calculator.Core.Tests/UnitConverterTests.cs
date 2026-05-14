using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class UnitConverterTests
{
    [Theory]
    [InlineData(1, UnitCategory.Length, "km", "m", 1000)]
    [InlineData(12, UnitCategory.Length, "in", "ft", 1)]
    [InlineData(1, UnitCategory.Weight, "kg", "g", 1000)]
    [InlineData(1, UnitCategory.Area, "pyeong", "m2", 3.30578512)]
    [InlineData(1, UnitCategory.Area, "acre", "ft2", 43560)]
    [InlineData(1, UnitCategory.Volume, "gal_us", "L", 3.78541178)]
    [InlineData(1, UnitCategory.Time, "h", "min", 60)]
    [InlineData(1, UnitCategory.Speed, "mach", "m/s", 340.29)]
    [InlineData(1, UnitCategory.Data, "MiB", "KiB", 1024)]
    [InlineData(1, UnitCategory.Pressure, "atm", "Pa", 101325)]
    [InlineData(1, UnitCategory.Energy, "kWh", "J", 3600000)]
    [InlineData(1, UnitCategory.Frequency, "MHz", "Hz", 1000000)]
    [InlineData(180, UnitCategory.Angle, "deg", "rad", 3.14159265)]
    public void Convert_ConvertsLinearUnits(
        decimal value,
        UnitCategory category,
        string fromUnit,
        string toUnit,
        decimal expected)
    {
        var converted = UnitConverter.Convert(value, category, fromUnit, toUnit);

        Assert.Equal(expected, decimal.Round(converted, 8));
    }

    [Theory]
    [InlineData(0, "C", "F", 32)]
    [InlineData(32, "F", "C", 0)]
    [InlineData(273.15, "K", "C", 0)]
    [InlineData(491.67, "R", "C", 0)]
    public void Convert_ConvertsTemperatureUnits(decimal value, string fromUnit, string toUnit, decimal expected)
    {
        var converted = UnitConverter.Convert(value, UnitCategory.Temperature, fromUnit, toUnit);

        Assert.Equal(expected, decimal.Round(converted, 8));
    }

    [Fact]
    public void Convert_RejectsUnsupportedUnit()
    {
        Assert.Throws<InvalidOperationException>(() =>
            UnitConverter.Convert(1m, UnitCategory.Length, "m", "kg"));
    }

    [Fact]
    public void GetUnits_ContainsProfessionalCatalog()
    {
        var allDefinitions = UnitConverter.GetAllUnitDefinitions();

        Assert.Equal(12, allDefinitions.Count);
        Assert.True(allDefinitions.Values.Sum(units => units.Count) >= 90);
        Assert.All(Enum.GetValues<UnitCategory>(), category =>
        {
            Assert.True(allDefinitions[category].Count >= 4);
            Assert.All(allDefinitions[category], unit => Assert.StartsWith("Unit_", unit.LabelKey));
        });
    }

    [Theory]
    [MemberData(nameof(CategoryCoveragePairs))]
    public void Convert_CoversEachCategory(decimal value, UnitCategory category, string fromUnit, string toUnit)
    {
        var converted = UnitConverter.Convert(value, category, fromUnit, toUnit);

        Assert.NotEqual(value, converted);
    }

    [Theory]
    [MemberData(nameof(RoundTripPairs))]
    public void Convert_RoundTripsAcrossCatalog(decimal value, UnitCategory category, string fromUnit, string toUnit)
    {
        var converted = UnitConverter.Convert(value, category, fromUnit, toUnit);
        var roundTripped = UnitConverter.Convert(converted, category, toUnit, fromUnit);

        Assert.InRange(Math.Abs(roundTripped - value), 0m, 0.000001m);
    }

    public static TheoryData<decimal, UnitCategory, string, string> CategoryCoveragePairs()
    {
        return new TheoryData<decimal, UnitCategory, string, string>
        {
            { 42m, UnitCategory.Length, "m", "ft" },
            { 42m, UnitCategory.Length, "nmi", "km" },
            { 42m, UnitCategory.Weight, "kg", "lb" },
            { 42m, UnitCategory.Weight, "ct", "mg" },
            { 42m, UnitCategory.Temperature, "C", "K" },
            { 42m, UnitCategory.Temperature, "F", "R" },
            { 42m, UnitCategory.Area, "ha", "acre" },
            { 42m, UnitCategory.Area, "pyeong", "m2" },
            { 42m, UnitCategory.Volume, "L", "cup" },
            { 42m, UnitCategory.Volume, "gal_uk", "gal_us" },
            { 42m, UnitCategory.Time, "week", "day" },
            { 42m, UnitCategory.Time, "year", "month" },
            { 42m, UnitCategory.Speed, "mph", "km/h" },
            { 42m, UnitCategory.Speed, "kn", "m/s" },
            { 42m, UnitCategory.Data, "MB", "MiB" },
            { 42m, UnitCategory.Data, "bit", "B" },
            { 42m, UnitCategory.Pressure, "bar", "psi" },
            { 42m, UnitCategory.Pressure, "mmHg", "kPa" },
            { 42m, UnitCategory.Energy, "kcal", "kJ" },
            { 42m, UnitCategory.Energy, "BTU", "J" },
            { 42m, UnitCategory.Frequency, "GHz", "MHz" },
            { 42m, UnitCategory.Frequency, "kHz", "Hz" },
            { 42m, UnitCategory.Angle, "turn", "deg" },
            { 42m, UnitCategory.Angle, "grad", "rad" }
        };
    }

    public static TheoryData<decimal, UnitCategory, string, string> RoundTripPairs()
    {
        var data = new TheoryData<decimal, UnitCategory, string, string>();
        foreach (var category in Enum.GetValues<UnitCategory>())
        {
            var units = UnitConverter.GetUnits(category);
            for (var i = 0; i < Math.Min(5, units.Count - 1); i++)
            {
                data.Add(123.456m + i, category, units[i], units[i + 1]);
            }
        }

        return data;
    }
}
