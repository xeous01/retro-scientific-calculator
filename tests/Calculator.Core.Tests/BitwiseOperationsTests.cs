using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class BitwiseOperationsTests
{
    [Theory]
    [InlineData(0b1100L, 0b1010L, 0b1000L)]
    [InlineData(0xFFL, 0x0FL, 0x0FL)]
    [InlineData(0L, 1L, 0L)]
    public void And_ReturnsBitwiseConjunction(long left, long right, long expected)
    {
        Assert.Equal(expected, BitwiseOperations.And(left, right));
    }

    [Theory]
    [InlineData(0b1100L, 0b1010L, 0b1110L)]
    [InlineData(0L, 0L, 0L)]
    public void Or_ReturnsBitwiseDisjunction(long left, long right, long expected)
    {
        Assert.Equal(expected, BitwiseOperations.Or(left, right));
    }

    [Theory]
    [InlineData(0b1100L, 0b1010L, 0b0110L)]
    [InlineData(0xFFL, 0xFFL, 0L)]
    public void Xor_ReturnsExclusiveOr(long left, long right, long expected)
    {
        Assert.Equal(expected, BitwiseOperations.Xor(left, right));
    }

    [Fact]
    public void Not_FlipsAllBits()
    {
        Assert.Equal(~0L, BitwiseOperations.Not(0L));
        Assert.Equal(0L, BitwiseOperations.Not(~0L));
    }

    [Theory]
    [InlineData(1L, 4, 16L)]
    [InlineData(1L, 0, 1L)]
    public void ShiftLeft_MultipliesByPowerOfTwo(long value, int amount, long expected)
    {
        Assert.Equal(expected, BitwiseOperations.ShiftLeft(value, amount));
    }

    [Theory]
    [InlineData(16L, 4, 1L)]
    [InlineData(1L, 0, 1L)]
    public void ShiftRight_DividesByPowerOfTwo(long value, int amount, long expected)
    {
        Assert.Equal(expected, BitwiseOperations.ShiftRight(value, amount));
    }

    [Fact]
    public void ShiftLeft_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseOperations.ShiftLeft(1L, -1));
    }

    [Fact]
    public void ShiftRight_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseOperations.ShiftRight(1L, -1));
    }
}
