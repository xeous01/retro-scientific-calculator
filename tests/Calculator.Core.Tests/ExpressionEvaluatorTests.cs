using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class ExpressionEvaluatorTests
{
    private readonly ExpressionEvaluator evaluator = new();

    [Theory]
    [InlineData("x", 2, 2)]
    [InlineData("2*x+1", 3, 7)]
    [InlineData("x^2", 4, 16)]
    [InlineData("x/2", 8, 4)]
    [InlineData("√(x)", 9, 3)]
    [InlineData("sqrt(x)", 16, 4)]
    [InlineData("sin(x)", 0, 0)]
    [InlineData("cos(x)", 0, 1)]
    [InlineData("tan(x)", 45, 1)]
    [InlineData("log(x)", 100, 2)]
    [InlineData("ln(e)", 0, 1)]
    [InlineData("exp(0)", 0, 1)]
    [InlineData("x!", 5, 120)]
    [InlineData("2x", 6, 12)]
    [InlineData("x(1+2)", 4, 12)]
    public void Evaluate_SupportsXSubstitution(string expression, double x, double expected)
    {
        var result = evaluator.Evaluate(
            expression,
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["x"] = (decimal)x },
            AngleMode.Degrees);

        Assert.Equal((decimal)expected, decimal.Round(result, 6));
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("√(-1)")]
    [InlineData("log(-1)")]
    [InlineData("unknown(x)")]
    public void TryEvaluate_ReturnsNullForDomainErrors(string expression)
    {
        var result = evaluator.TryEvaluate(
            expression,
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["x"] = 1m });

        Assert.Null(result);
    }
}
