using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class UnitConverterTests
{
    [Theory]
    [InlineData(1, UnitCategory.Length, "km", "m", 1000)]
    [InlineData(12, UnitCategory.Length, "in", "ft", 1)]
    [InlineData(1, UnitCategory.Weight, "kg", "g", 1000)]
    [InlineData(1, UnitCategory.Time, "h", "min", 60)]
    [InlineData(1, UnitCategory.Data, "MB", "KB", 1024)]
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
}
