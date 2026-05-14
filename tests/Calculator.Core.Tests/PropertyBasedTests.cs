using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class PropertyBasedTests
{
    private readonly ExpressionEvaluator evaluator = new();

    [Fact]
    public void AdditionAndSubtraction_RoundTripForIntegerPairs()
    {
        for (var a = -50; a <= 49; a++)
        {
            var b = 101 - a;
            var result = evaluator.Evaluate($"(({a})+({b}))-({b})");

            Assert.Equal(a, (int)result);
        }
    }

    [Fact]
    public void MultiplicationAndDivision_RoundTripForNonZeroIntegerPairs()
    {
        for (var a = -50; a <= 49; a++)
        {
            var b = a == 0 ? 7 : a;
            var result = evaluator.Evaluate($"(({a})*({b}))/({b})");

            Assert.Equal(a, (int)result);
        }
    }

    [Fact]
    public void UnitConversion_RoundTripsRepresentativeCatalogPairs()
    {
        var checkedPairs = 0;
        foreach (var category in Enum.GetValues<UnitCategory>())
        {
            var units = UnitConverter.GetUnits(category);
            for (var index = 0; index < units.Count - 1 && checkedPairs < 60; index++)
            {
                var value = 10m + checkedPairs;
                var converted = UnitConverter.Convert(value, category, units[index], units[index + 1]);
                var roundTripped = UnitConverter.Convert(converted, category, units[index + 1], units[index]);

                Assert.InRange(Math.Abs(roundTripped - value), 0m, 0.000001m);
                checkedPairs++;
            }
        }

        Assert.True(checkedPairs >= 50);
    }
}
