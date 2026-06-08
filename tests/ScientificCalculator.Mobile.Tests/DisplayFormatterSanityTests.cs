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
    public void FormatForDisplay_DoesNotTruncateLongText()
    {
        var value = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUV";
        var formatted = formatter.FormatForDisplay(value);

        Assert.Equal(value, formatted);
    }

    [Fact]
    public void FormatForDisplay_DoesNotNeedLandscapeToPreserveLongText()
    {
        var value = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUV";
        var formatted = formatter.FormatForDisplay(value, isLandscape: true);

        Assert.Equal(value, formatted);
    }

    [Fact]
    public void FormatForDisplay_GroupsOversizedIntegerWithoutDecimalParsing()
    {
        var formatted = formatter.FormatForDisplay("999999999999999999999999999999999999999999999999", isLandscape: true);

        Assert.Equal("999,999,999,999,999,999,999,999,999,999,999,999,999,999,999,999", formatted);
    }

    [Fact]
    public void GetResultFontSize_KeepsPortraitSizeForLongValues()
    {
        Assert.Equal(formatter.GetResultFontSize("12345678"), formatter.GetResultFontSize("123456789012345678901"));
        Assert.Equal(33, formatter.GetResultFontSize("1,234,567,890"));
    }

    [Fact]
    public void GetResultFontSize_UsesFixedLandscapeSize()
    {
        Assert.Equal(22.6, formatter.GetResultFontSize("999", isLandscape: true));
        Assert.Equal(22.6, formatter.GetResultFontSize("123456789012345678901234567890123456789012345678", isLandscape: true));
    }
}
