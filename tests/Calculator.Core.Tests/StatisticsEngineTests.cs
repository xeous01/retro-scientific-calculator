using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class StatisticsEngineTests
{
    [Fact]
    public void Calculate_ReturnsBasicStatisticsForOddCount()
    {
        var result = StatisticsEngine.Calculate([1m, 2m, 3m, 4m, 5m]);

        Assert.Equal(5, result.Count);
        Assert.Equal(15m, result.Sum);
        Assert.Equal(3m, result.Mean);
        Assert.Equal(3m, result.Median);
        Assert.Equal(1m, result.Min);
        Assert.Equal(5m, result.Max);
        Assert.Equal(2m, result.Variance);
    }

    [Fact]
    public void Calculate_ReturnsMedianForEvenCount()
    {
        var result = StatisticsEngine.Calculate([10m, 2m, 4m, 8m]);

        Assert.Equal(6m, result.Median);
    }

    [Fact]
    public void Calculate_RejectsEmptyInput()
    {
        Assert.Throws<InvalidOperationException>(() => StatisticsEngine.Calculate([]));
    }
}
