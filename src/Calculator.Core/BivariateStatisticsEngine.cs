namespace Calculator.Core;

public sealed record BivariateStatisticsResult(
    int Count,
    decimal SumX,
    decimal SumY,
    decimal SumX2,
    decimal SumY2,
    decimal SumXY,
    decimal MeanX,
    decimal MeanY,
    decimal SampleStandardDeviationX,
    decimal SampleStandardDeviationY,
    decimal SampleCovariance,
    decimal? PearsonR)
{
    public bool HasCorrelation => PearsonR.HasValue;
}

public static class BivariateStatisticsEngine
{
    public static BivariateStatisticsResult Calculate(IEnumerable<(decimal X, decimal Y)> points)
    {
        var data = points.ToList();
        if (data.Count < 2)
        {
            throw new InvalidOperationException("At least two points are required.");
        }

        var sumX = data.Sum(point => point.X);
        var sumY = data.Sum(point => point.Y);
        var sumX2 = data.Sum(point => point.X * point.X);
        var sumY2 = data.Sum(point => point.Y * point.Y);
        var sumXY = data.Sum(point => point.X * point.Y);
        var meanX = sumX / data.Count;
        var meanY = sumY / data.Count;
        var centeredXX = data.Sum(point => (point.X - meanX) * (point.X - meanX));
        var centeredYY = data.Sum(point => (point.Y - meanY) * (point.Y - meanY));
        var centeredXY = data.Sum(point => (point.X - meanX) * (point.Y - meanY));
        var sampleVarianceX = centeredXX / (data.Count - 1);
        var sampleVarianceY = centeredYY / (data.Count - 1);
        var sampleCovariance = centeredXY / (data.Count - 1);
        decimal? pearson = centeredXX == 0m || centeredYY == 0m
            ? null
            : centeredXY / (decimal)Math.Sqrt((double)(centeredXX * centeredYY));

        return new BivariateStatisticsResult(
            data.Count,
            sumX,
            sumY,
            sumX2,
            sumY2,
            sumXY,
            meanX,
            meanY,
            (decimal)Math.Sqrt((double)sampleVarianceX),
            (decimal)Math.Sqrt((double)sampleVarianceY),
            sampleCovariance,
            pearson);
    }
}
