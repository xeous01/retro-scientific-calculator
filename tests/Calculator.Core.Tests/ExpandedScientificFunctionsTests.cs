using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class ExpandedScientificFunctionsTests
{
    [Theory]
    [InlineData("asin(0.5)", "30")]
    [InlineData("acos(0.5)", "60")]
    [InlineData("atan(1)", "45")]
    public void Press_EvaluatesInverseTrigInDegreeMode(string expression, string expected)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression(expression);
        calculator.Press("=");

        Assert.Equal(expected, calculator.Display);
    }

    [Fact]
    public void Press_EvaluatesInverseTrigInRadianMode()
    {
        var calculator = new StandardCalculatorEngine();
        calculator.ToggleAngleMode();

        calculator.SetExpression("asin(1)");
        calculator.Press("=");

        Assert.Equal("1.5707963267949", calculator.Display);
    }

    [Fact]
    public void Press_ReportsErrorForInverseTrigDomainError()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("acos(2)");
        calculator.Press("=");

        Assert.Equal("Error", calculator.Display);
        Assert.Empty(calculator.History);
    }

    [Theory]
    [InlineData("sinh(0)", "0")]
    [InlineData("cosh(0)", "1")]
    [InlineData("tanh(0)", "0")]
    [InlineData("asinh(0)", "0")]
    [InlineData("acosh(1)", "0")]
    [InlineData("atanh(0)", "0")]
    public void Press_EvaluatesHyperbolicFunctions(string expression, string expected)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression(expression);
        calculator.Press("=");

        Assert.Equal(expected, calculator.Display);
    }

    [Fact]
    public void TryPreviewExpression_PreviewsNewScientificFunctionsWithoutAddingHistory()
    {
        var calculator = new StandardCalculatorEngine();

        var previewed = calculator.TryPreviewExpression("asin(0.5)+cosh(0)", out var result);

        Assert.True(previewed);
        Assert.Equal("31", result);
        Assert.Empty(calculator.History);
    }
}
