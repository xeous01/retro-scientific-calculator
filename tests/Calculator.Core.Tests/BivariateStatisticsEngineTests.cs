using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class BivariateStatisticsEngineTests
{
    [Fact]
    public void Calculate_ReturnsSummaryForPairedData()
    {
        var result = BivariateStatisticsEngine.Calculate([
            (1m, 2m),
            (2m, 4m),
            (3m, 6m)
        ]);

        Assert.Equal(3, result.Count);
        Assert.Equal(6m, result.SumX);
        Assert.Equal(12m, result.SumY);
        Assert.Equal(14m, result.SumX2);
        Assert.Equal(56m, result.SumY2);
        Assert.Equal(28m, result.SumXY);
        Assert.Equal(2m, result.MeanX);
        Assert.Equal(4m, result.MeanY);
        Assert.Equal(2m, result.SampleCovariance);
        Assert.Equal(1m, result.PearsonR);
    }

    [Fact]
    public void Calculate_ReturnsNoCorrelationWhenEitherAxisIsConstant()
    {
        var result = BivariateStatisticsEngine.Calculate([
            (1m, 5m),
            (2m, 5m),
            (3m, 5m)
        ]);

        Assert.False(result.HasCorrelation);
        Assert.Null(result.PearsonR);
    }

    [Fact]
    public void Calculate_RequiresAtLeastTwoPairs()
    {
        Assert.Throws<InvalidOperationException>(() => BivariateStatisticsEngine.Calculate([(1m, 2m)]));
    }
}
