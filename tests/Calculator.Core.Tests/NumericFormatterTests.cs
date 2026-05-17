using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class NumericFormatterTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(-5, "-5")]
    [InlineData(1000, "1000")]
    public void Format_ExactIntegers_NoTrailingZeros(int value, string expected)
    {
        Assert.Equal(expected, NumericFormatter.Format((decimal)value));
    }

    [Fact]
    public void Format_OneAndOneHalf_TrimmedDecimal()
    {
        Assert.Equal("1.5", NumericFormatter.Format(1.5m));
    }

    [Fact]
    public void Format_PiTo10Digits()
    {
        Assert.Equal("3.141592654", NumericFormatter.Format((decimal)Math.PI));
    }

    [Fact]
    public void Format_VerySmallValue_UsesScientificNotation()
    {
        var text = NumericFormatter.Format(0.00001m);
        Assert.Contains("e", text);
    }

    [Fact]
    public void Format_VeryLargeValue_UsesScientificNotation()
    {
        var text = NumericFormatter.Format(123456789012m);
        Assert.Contains("e", text);
    }

    [Fact]
    public void Format_NegativeValue_PreservesSign()
    {
        Assert.Equal("-3.14159", NumericFormatter.Format(-3.14159m));
    }

    [Theory]
    [InlineData(0.5, "0.5")]
    [InlineData(0.125, "0.125")]
    public void Format_ExactFractions_NoUnnecessaryDigits(double value, string expected)
    {
        Assert.Equal(expected, NumericFormatter.Format((decimal)value));
    }

    [Fact]
    public void Format_NaN_PassesThrough()
    {
        Assert.Equal("NaN", NumericFormatter.Format(double.NaN));
    }

    [Fact]
    public void Format_Infinity_PassesThrough()
    {
        Assert.Equal("Infinity", NumericFormatter.Format(double.PositiveInfinity));
    }
}
