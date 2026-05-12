using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class CalculatorEngineTests
{
    [Fact]
    public void Evaluate_UsesOperatorPrecedence()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("1+2*3");

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(7d, result.Value, 10);
    }

    [Theory]
    [InlineData("(1+2)*3", 9)]
    [InlineData("-5+2", -3)]
    [InlineData("2^3^2", 512)]
    [InlineData("sqrt(81)", 9)]
    [InlineData("log(1000)", 3)]
    [InlineData("ln(e)", 1)]
    [InlineData("5!", 120)]
    [InlineData("pi", Math.PI)]
    public void Evaluate_SupportsScientificExpressions(string expression, double expected)
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate(expression);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(expected, result.Value, 10);
    }

    [Fact]
    public void Evaluate_UsesDegreesForTrigonometryWhenAngleModeIsDegrees()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("sin(30)+cos(60)+tan(45)", AngleMode.Degrees);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(2d, result.Value, 10);
    }

    [Fact]
    public void Evaluate_UsesRadiansForTrigonometryWhenAngleModeIsRadians()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("sin(pi/2)", AngleMode.Radians);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(1d, result.Value, 10);
    }

    [Fact]
    public void Evaluate_ConvertsInverseTrigonometryResultToDegrees()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("asin(0.5)", AngleMode.Degrees);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(30d, result.Value, 10);
    }

    [Fact]
    public void Evaluate_ReturnsErrorForInvalidExpression()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("sqrt(-1)");

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorMessage);
    }
}
