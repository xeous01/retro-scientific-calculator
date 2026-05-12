using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class SmartParenthesisPolicyTests
{
    [Theory]
    [InlineData("", "(")]
    [InlineData("1 + ", "(")]
    [InlineData("√(", "(")]
    [InlineData("2", "(")]
    [InlineData("(1 + 2)", "(")]
    public void GetNextToken_InsertsOpeningParenthesisWhenStartingOrMultiplying(string expression, string expected)
    {
        Assert.Equal(expected, SmartParenthesisPolicy.GetNextToken(expression));
    }

    [Theory]
    [InlineData("(1 + 2", ")")]
    [InlineData("1 + (2 × 3", ")")]
    [InlineData("√(9", ")")]
    public void GetNextToken_InsertsClosingParenthesisWhenExpressionHasOpenGroup(string expression, string expected)
    {
        Assert.Equal(expected, SmartParenthesisPolicy.GetNextToken(expression));
    }
}
