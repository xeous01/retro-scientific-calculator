using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class BaseConverterTests
{
    [Theory]
    [InlineData("255", NumberBase.Decimal, NumberBase.Hexadecimal, "FF")]
    [InlineData("FF", NumberBase.Hexadecimal, NumberBase.Decimal, "255")]
    [InlineData("1010", NumberBase.Binary, NumberBase.Decimal, "10")]
    [InlineData("64", NumberBase.Octal, NumberBase.Binary, "110100")]
    public void Convert_ConvertsBetweenSupportedBases(
        string value,
        NumberBase fromBase,
        NumberBase toBase,
        string expected)
    {
        var converted = BaseConverter.Convert(value, fromBase, toBase);

        Assert.Equal(expected, converted);
    }

    [Fact]
    public void Convert_RejectsInvalidDigitsForBase()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BaseConverter.Convert("102", NumberBase.Binary, NumberBase.Decimal));

        Assert.Contains("invalid digits", exception.Message);
    }
}
