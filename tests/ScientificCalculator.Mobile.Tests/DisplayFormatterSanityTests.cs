using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests;

public sealed class DisplayFormatterSanityTests
{
    private readonly DisplayFormatter formatter = new();

    [Fact]
    public void FormatForDisplay_AddsThousandsSeparators()
    {
        Assert.Equal("1,002", formatter.FormatForDisplay("1002"));
    }

    [Fact]
    public void FormatForDisplay_PreservesErrorText()
    {
        Assert.Equal("Error", formatter.FormatForDisplay("Error"));
    }

    [Fact]
    public void FormatForDisplay_TruncatesLongText()
    {
        var formatted = formatter.FormatForDisplay("abcdefghijklmnopqrstuvwxyz");

        Assert.Equal(24, formatted.Length);
    }

    [Fact]
    public void GetResultFontSize_ShrinksLongValues()
    {
        Assert.True(formatter.GetResultFontSize("123456789012345678901") < formatter.GetResultFontSize("12345678"));
    }
}
