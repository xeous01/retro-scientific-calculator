using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class ResultLockedInputPolicyTests
{
    [Theory]
    [InlineData("+")]
    [InlineData("−")]
    [InlineData("×")]
    [InlineData("÷")]
    [InlineData("^")]
    [InlineData("%")]
    [InlineData("!")]
    [InlineData("x²")]
    [InlineData("1/x")]
    public void ShouldContinueFromResult_IsTrueForBinaryAndUnaryOperators(string key)
    {
        Assert.True(ResultLockedInputPolicy.ShouldContinueFromResult(key));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("5")]
    [InlineData(".")]
    [InlineData("(")]
    [InlineData("√")]
    [InlineData("π")]
    [InlineData("sin")]
    [InlineData("AC")]
    public void ShouldContinueFromResult_IsFalseForFreshInputs(string key)
    {
        Assert.False(ResultLockedInputPolicy.ShouldContinueFromResult(key));
    }
}
