using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class LinearRegressionTests
{
    [Theory]
    [MemberData(nameof(RegressionAccuracyCases))]
    public void Calculate_ReturnsExpectedAccuracyMetrics(
        (decimal X, decimal Y)[] points,
        decimal slope,
        decimal intercept,
        decimal pearson)
    {
        var result = LinearRegression.Calculate(points);

        Assert.Equal(points.Length, result.Count);
        Assert.Equal(slope, decimal.Round(result.Slope, 6));
        Assert.Equal(intercept, decimal.Round(result.Intercept, 6));
        Assert.Equal(pearson, decimal.Round(result.PearsonR, 6));
        Assert.Equal(decimal.Round(pearson * pearson, 6), decimal.Round(result.RSquared, 6));
    }

    [Fact]
    public void Calculate_RejectsSinglePoint()
    {
        Assert.Throws<InvalidOperationException>(() => LinearRegression.Calculate([(1m, 2m)]));
    }

    [Fact]
    public void Calculate_RejectsConstantX()
    {
        Assert.Throws<InvalidOperationException>(() => LinearRegression.Calculate([(1m, 2m), (1m, 3m)]));
    }

    [Fact]
    public void Calculate_AllowsConstantY()
    {
        var result = LinearRegression.Calculate([(1m, 2m), (2m, 2m)]);

        Assert.Equal(0m, result.Slope);
        Assert.Equal(2m, result.Intercept);
        Assert.False(result.HasCorrelation);
    }

    public static TheoryData<(decimal X, decimal Y)[], decimal, decimal, decimal> RegressionAccuracyCases()
    {
        return new TheoryData<(decimal X, decimal Y)[], decimal, decimal, decimal>
        {
            { [(0m, 0m), (1m, 1m), (2m, 2m), (3m, 3m)], 1m, 0m, 1m },
            { [(0m, 10m), (1m, 8m), (2m, 6m), (3m, 4m)], -2m, 10m, -1m },
            { [(-2m, -5m), (0m, -1m), (2m, 3m)], 2m, -1m, 1m },
            { [(1m, 2m), (2m, 2.5m), (3m, 3m), (4m, 3.5m)], 0.5m, 1.5m, 1m },
            { [(1m, 1m), (2m, 4m), (3m, 9m), (4m, 16m)], 5m, -5m, 0.984374m },
        };
    }
}
