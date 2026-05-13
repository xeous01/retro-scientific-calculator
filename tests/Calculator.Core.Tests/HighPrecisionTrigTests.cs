using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class HighPrecisionTrigTests
{
    [Theory]
    [InlineData("sin(30)", "0.5")]
    [InlineData("cos(60)", "0.5")]
    [InlineData("tan(45)", "1")]
    [InlineData("sin(390)", "0.5")]
    public void Press_UsesCleanSpecialAngleResultsInDegreeMode(string expression, string expected)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression(expression);
        calculator.Press("=");

        Assert.Equal(expected, calculator.Display);
    }

    [Fact]
    public void Press_ReportsErrorForUndefinedSpecialAngleTangent()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("tan(90)");
        calculator.Press("=");

        Assert.Equal("Error", calculator.Display);
    }
}
