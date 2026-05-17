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
        Assert.Equal(2m, result.Q1);
        Assert.Equal(4m, result.Q3);
        Assert.Equal(2m, result.Iqr);
        Assert.Equal(4m, result.Range);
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

    [Theory]
    [InlineData(new[] { 1, 1, 2, 3 }, "1")]
    [InlineData(new[] { 1, 1, 2, 2, 3 }, "1,2")]
    [InlineData(new[] { 1, 2, 3 }, "")]
    public void Calculate_ReturnsModes(int[] values, string expected)
    {
        var result = StatisticsEngine.Calculate(values.Select(value => (decimal)value));

        Assert.Equal(expected, string.Join(",", result.Mode));
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5 }, 2, 4)]
    [InlineData(new[] { 1, 2, 3, 4 }, 1.5, 3.5)]
    [InlineData(new[] { 7 }, 7, 7)]
    public void Calculate_UsesTukeyHingesForQuartiles(int[] values, double q1, double q3)
    {
        var result = StatisticsEngine.Calculate(values.Select(value => (decimal)value));

        Assert.Equal((decimal)q1, result.Q1);
        Assert.Equal((decimal)q3, result.Q3);
    }

    [Fact]
    public void Calculate_ReturnsSampleMetrics()
    {
        var result = StatisticsEngine.Calculate([2m, 4m, 4m, 4m, 5m, 5m, 7m, 9m]);

        Assert.Equal(4m, result.Variance);
        Assert.Equal(4.571428571m, decimal.Round(result.SampleVariance, 9));
        Assert.Equal(0.755928946m, decimal.Round(result.StandardError, 9));
    }

    [Fact]
    public void Calculate_ReturnsShapeMetrics()
    {
        var result = StatisticsEngine.Calculate([1m, 2m, 2m, 3m, 9m]);

        Assert.True(result.Skewness > 0);
        Assert.True(result.Kurtosis > -3);
    }

    [Theory]
    [MemberData(nameof(RegressionCases))]
    public void LinearRegression_ReturnsExpectedModel((decimal X, decimal Y)[] points, decimal slope, decimal intercept)
    {
        var result = LinearRegression.Calculate(points);

        Assert.Equal(slope, decimal.Round(result.Slope, 6));
        Assert.Equal(intercept, decimal.Round(result.Intercept, 6));
        Assert.InRange(result.RSquared, 0.999999m, 1.000001m);
    }

    [Fact]
    public void LinearRegression_ReturnsPearsonForAnscombeLikeSeries()
    {
        var result = LinearRegression.Calculate([
            (10m, 8.04m), (8m, 6.95m), (13m, 7.58m), (9m, 8.81m),
            (11m, 8.33m), (14m, 9.96m), (6m, 7.24m), (4m, 4.26m),
            (12m, 10.84m), (7m, 4.82m), (5m, 5.68m)
        ]);

        Assert.Equal(0.500091m, decimal.Round(result.Slope, 6));
        Assert.Equal(3.000091m, decimal.Round(result.Intercept, 6));
        Assert.Equal(0.666542m, decimal.Round(result.RSquared, 6));
    }

    [Fact]
    public void LinearRegression_AllowsConstantYSeries()
    {
        var result = LinearRegression.Calculate([
            (1m, 5m),
            (2m, 5m),
            (3m, 5m)
        ]);

        Assert.Equal(0m, result.Slope);
        Assert.Equal(5m, result.Intercept);
        Assert.False(result.HasCorrelation);
    }

    [Fact]
    public void LinearRegression_RejectsConstantXSeries()
    {
        Assert.Throws<InvalidOperationException>(() => LinearRegression.Calculate([
            (2m, 1m),
            (2m, 3m),
            (2m, 5m)
        ]));
    }

    [Theory]
    [MemberData(nameof(BoundarySeries))]
    public void Calculate_DoesNotThrowForBoundarySeries(decimal[] values)
    {
        var result = StatisticsEngine.Calculate(values);

        Assert.Equal(values.Length, result.Count);
    }

    [Theory]
    [InlineData(new[] { 42 }, 0, 0, 0)]
    [InlineData(new[] { 2, 2, 2 }, 0, 0, 0)]
    [InlineData(new[] { 0, 10 }, 10, 10, 50)]
    [InlineData(new[] { -5, 0, 5 }, 10, 5, 25)]
    [InlineData(new[] { 1, 3, 7, 9 }, 8, 6, 13.333333)]
    [InlineData(new[] { -1, 1, 3, 5, 7, 9 }, 10, 6, 14)]
    [InlineData(new[] { 1, 2, 3, 4, 100 }, 99, 2, 1902.5)]
    public void Calculate_ReturnsExpectedSpreadMetrics(int[] values, double range, double iqr, double sampleVariance)
    {
        var result = StatisticsEngine.Calculate(values.Select(value => (decimal)value));

        Assert.Equal((decimal)range, result.Range);
        Assert.Equal((decimal)iqr, result.Iqr);
        Assert.Equal((decimal)sampleVariance, decimal.Round(result.SampleVariance, 6));
    }

    [Theory]
    [InlineData(new[] { 3 }, 0, 0)]
    [InlineData(new[] { 1, 2 }, 0, -2)]
    [InlineData(new[] { 3, 3, 3 }, 0, 0)]
    [InlineData(new[] { 1, 2, 2, 2, 3 }, 0, -0.5)]
    [InlineData(new[] { 1, 2, 3, 4, 5 }, 0, -1.3)]
    [InlineData(new[] { 1, 1, 2, 3, 10 }, 1.328592, 0.007017)]
    [InlineData(new[] { -10, -3, 0, 3, 10 }, 0, -0.878756)]
    public void Calculate_ReturnsExpectedShapeMetrics(int[] values, double skewness, double kurtosis)
    {
        var result = StatisticsEngine.Calculate(values.Select(value => (decimal)value));

        Assert.Equal((decimal)skewness, decimal.Round(result.Skewness, 6));
        Assert.Equal((decimal)kurtosis, decimal.Round(result.Kurtosis, 6));
    }

    public static TheoryData<(decimal X, decimal Y)[], decimal, decimal> RegressionCases()
    {
        return new TheoryData<(decimal X, decimal Y)[], decimal, decimal>
        {
            { [(0m, 1m), (1m, 3m), (2m, 5m)], 2m, 1m },
            { [(1m, 1m), (2m, 2m), (3m, 3m)], 1m, 0m },
            { [(1m, 5m), (2m, 3m), (3m, 1m)], -2m, 7m }
        };
    }

    public static TheoryData<decimal[]> BoundarySeries()
    {
        return new TheoryData<decimal[]>
        {
            { [1m] },
            { [2m, 2m, 2m] },
            { [-10m, 0m, 10m] },
            { [0.1m, 0.2m, 0.3m] }
        };
    }
}
