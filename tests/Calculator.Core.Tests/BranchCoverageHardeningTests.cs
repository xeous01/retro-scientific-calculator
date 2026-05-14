using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class BranchCoverageHardeningTests
{
    private readonly ExpressionEvaluator evaluator = new(42m);

    [Theory]
    [InlineData("asinh(0)", 0)]
    [InlineData("acosh(1)", 0)]
    [InlineData("atanh(0)", 0)]
    [InlineData("asin(1)", 90)]
    [InlineData("acos(1)", 0)]
    [InlineData("atan(1)", 45)]
    [InlineData("sinh(0)", 0)]
    [InlineData("cosh(0)", 1)]
    [InlineData("tanh(0)", 0)]
    [InlineData("sin(30)", 0.5)]
    [InlineData("cos(60)", 0.5)]
    [InlineData("tan(45)", 1)]
    [InlineData("sqrt(9)", 3)]
    [InlineData("log(1000)", 3)]
    [InlineData("ln(e)", 1)]
    [InlineData("exp(0)", 1)]
    public void Evaluate_CoversSupportedFunctionBranches(string expression, double expected)
    {
        var result = evaluator.Evaluate(expression, angleMode: AngleMode.Degrees);

        Assert.Equal((decimal)expected, decimal.Round(result, 6));
    }

    [Theory]
    [InlineData("+5", 5)]
    [InlineData("-5", -5)]
    [InlineData("−5", -5)]
    [InlineData("2*3", 6)]
    [InlineData("8/4", 2)]
    [InlineData("2π", 6.283185)]
    [InlineData("2 e", 5.436564)]
    [InlineData("2sqrt(9)", 6)]
    [InlineData("2ANS", 84)]
    [InlineData("1e2", 100)]
    [InlineData("1E-2", 0.01)]
    [InlineData("1e+2", 100)]
    [InlineData("0!", 1)]
    [InlineData("1!", 1)]
    public void Evaluate_CoversParserOperatorAndTokenBranches(string expression, double expected)
    {
        var result = evaluator.Evaluate(expression, angleMode: AngleMode.Degrees);

        Assert.Equal((decimal)expected, decimal.Round(result, 6));
    }

    [Theory]
    [InlineData("sin 1")]
    [InlineData("sin(1")]
    [InlineData("(1+2")]
    [InlineData("1 2")]
    [InlineData(".")]
    [InlineData("1e")]
    [InlineData("1e+")]
    [InlineData("missing")]
    [InlineData("sqrt(-1)")]
    [InlineData("(-1)!")]
    [InlineData("1.5!")]
    [InlineData("28!")]
    [InlineData("log(0)")]
    [InlineData("ln(0)")]
    public void Evaluate_CoversParserErrorBranches(string expression)
    {
        Assert.Throws<InvalidOperationException>(() => evaluator.Evaluate(expression));
    }

    [Fact]
    public void TryEvaluate_ReturnsNullForDecimalOverflow()
    {
        var result = evaluator.TryEvaluate("79228162514264337593543950335+1");

        Assert.Null(result);
    }

    [Theory]
    [InlineData("-", "−")]
    [InlineData("*", "×")]
    [InlineData("/", "÷")]
    [InlineData("^", "^")]
    public void Press_NormalizesOperatorAliases(string key, string expected)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press("7");
        calculator.Press(key);

        Assert.Equal("7" + expected, calculator.Expression);
    }

    [Theory]
    [InlineData("(")]
    [InlineData(")")]
    [InlineData(".")]
    [InlineData("%")]
    [InlineData("√")]
    [InlineData("π")]
    [InlineData("!")]
    [InlineData("e")]
    [InlineData("ANS")]
    public void Press_AppendsSingleTokenKeys(string key)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press(key);

        Assert.Equal(key, calculator.Expression);
    }

    [Theory]
    [InlineData("sin")]
    [InlineData("cos")]
    [InlineData("tan")]
    [InlineData("asin")]
    [InlineData("acos")]
    [InlineData("atan")]
    [InlineData("sinh")]
    [InlineData("cosh")]
    [InlineData("tanh")]
    [InlineData("asinh")]
    [InlineData("acosh")]
    [InlineData("atanh")]
    [InlineData("log")]
    [InlineData("ln")]
    public void Press_AppendsFunctionKeysWithOpenParenthesis(string key)
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press(key);

        Assert.Equal(key + "(", calculator.Expression);
    }

    [Fact]
    public void Press_IgnoresUnknownMultiCharacterKey()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press("noop");

        Assert.Equal(string.Empty, calculator.Expression);
    }

    [Fact]
    public void Press_BackspaceClearsSingleCharacterExpression()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press("9");
        calculator.Press("⌫");

        Assert.Equal(string.Empty, calculator.Expression);
    }

    [Fact]
    public void Press_OneOverXWrapsExistingExpression()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press("8");
        calculator.Press("+");
        calculator.Press("2");
        calculator.Press("1/x");

        Assert.Equal("1/(8+2)", calculator.Expression);
    }

    [Fact]
    public void Press_RecoversFromErrorOnNextInput()
    {
        var calculator = new StandardCalculatorEngine();
        calculator.SetExpression("1/0");
        calculator.Press("=");

        calculator.Press("7");

        Assert.Equal("1/07", calculator.Expression);
        Assert.Equal("0", calculator.Display);
    }

    [Fact]
    public void Apply_EmptyExpressionDoesNotMutateDisplayOrHistory()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.Press("=");

        Assert.Equal("0", calculator.Display);
        Assert.Empty(calculator.History);
    }

    [Fact]
    public void UpdateHistoryNote_IgnoresStaleEntry()
    {
        var calculator = new StandardCalculatorEngine();
        var staleEntry = new StandardHistoryEntry("1+1", "2", DateTimeOffset.Now);

        calculator.UpdateHistoryNote(staleEntry, "ignored");

        Assert.Empty(calculator.History);
    }
}
