using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class CalculatorEngineErrorTests
{
    [Fact]
    public void Evaluate_RejectsEmptyExpression()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("");

        Assert.False(result.IsSuccess);
        Assert.Equal("Expression is empty", result.ErrorMessage);
    }

    [Fact]
    public void Evaluate_ReportsDivideByZero()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("1/0");

        Assert.False(result.IsSuccess);
        Assert.Equal("Cannot divide by zero", result.ErrorMessage);
    }

    [Fact]
    public void Evaluate_ReportsInvalidExpression()
    {
        var engine = new CalculatorEngine();

        var result = engine.Evaluate("1+");

        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }
}
