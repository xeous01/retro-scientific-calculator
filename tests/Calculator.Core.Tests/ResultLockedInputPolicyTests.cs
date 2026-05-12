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
    [InlineData("0")]
    [InlineData("5")]
    [InlineData(".")]
    [InlineData("(")]
    [InlineData("√")]
    [InlineData("π")]
    public void ShouldContinueFromResult_IsFalseForEveryButtonKey(string key)
    {
        Assert.False(ResultLockedInputPolicy.ShouldContinueFromResult(key));
    }
}
