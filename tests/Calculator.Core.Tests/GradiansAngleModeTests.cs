using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class GradiansAngleModeTests
{
    [Fact]
    public void Sin100Gradians_EqualsOne()
    {
        var evaluator = new ExpressionEvaluator();
        var result = evaluator.Evaluate("sin(100)", angleMode: AngleMode.Gradians);
        Assert.Equal(1m, Math.Round(result, 6));
    }

    [Fact]
    public void Cos200Gradians_EqualsMinusOne()
    {
        var evaluator = new ExpressionEvaluator();
        var result = evaluator.Evaluate("cos(200)", angleMode: AngleMode.Gradians);
        Assert.Equal(-1m, Math.Round(result, 6));
    }

    [Fact]
    public void Asin1Gradians_Returns100()
    {
        var value = ExpandedScientificFunctions.Asin(1m, AngleMode.Gradians);
        Assert.Equal(100m, Math.Round(value, 6));
    }

    [Fact]
    public void ToggleAngleMode_Cycles_Deg_Rad_Grad()
    {
        var engine = new StandardCalculatorEngine();
        Assert.Equal(AngleMode.Degrees, engine.AngleMode);

        engine.ToggleAngleMode();
        Assert.Equal(AngleMode.Radians, engine.AngleMode);

        engine.ToggleAngleMode();
        Assert.Equal(AngleMode.Gradians, engine.AngleMode);

        engine.ToggleAngleMode();
        Assert.Equal(AngleMode.Degrees, engine.AngleMode);
    }
}
