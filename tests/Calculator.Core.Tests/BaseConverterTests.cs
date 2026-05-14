using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class BaseConverterTests
{
    [Theory]
    [InlineData("1010", NumberBase.Binary, NumberBase.Decimal, "10")]
    [InlineData("17", NumberBase.Octal, NumberBase.Hexadecimal, "F")]
    [InlineData("255", NumberBase.Decimal, NumberBase.Hexadecimal, "FF")]
    [InlineData("ff", NumberBase.Hexadecimal, NumberBase.Binary, "11111111")]
    public void Convert_ConvertsBetweenSupportedBases(string value, NumberBase fromBase, NumberBase toBase, string expected)
    {
        Assert.Equal(expected, BaseConverter.Convert(value, fromBase, toBase));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_RejectsBlankValues(string value)
    {
        Assert.Throws<InvalidOperationException>(() => BaseConverter.Parse(value, NumberBase.Decimal));
    }

    [Fact]
    public void Parse_RejectsInvalidDigits()
    {
        Assert.Throws<InvalidOperationException>(() => BaseConverter.Parse("102", NumberBase.Binary));
    }

    [Fact]
    public void Parse_RejectsOverflow()
    {
        Assert.Throws<InvalidOperationException>(() => BaseConverter.Parse("999999999999999999999999", NumberBase.Decimal));
    }

    [Fact]
    public void Format_UsesUppercaseHex()
    {
        Assert.Equal("BEEF", BaseConverter.Format(48879, NumberBase.Hexadecimal));
    }
}
