using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests;

public sealed class CalculatorEngineFactorySanityTests
{
    [Fact]
    public void CreateStandardEngine_ReturnsIndependentEngines()
    {
        var factory = new CalculatorEngineFactory();

        var first = factory.CreateStandardEngine();
        var second = factory.CreateStandardEngine();

        Assert.NotSame(first, second);
    }
}
