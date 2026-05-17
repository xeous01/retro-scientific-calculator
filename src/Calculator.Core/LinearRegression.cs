namespace Calculator.Core;

public sealed record LinearRegressionResult(
    int Count,
    decimal Slope,
    decimal Intercept,
    decimal RSquared,
    decimal PearsonR,
    bool HasCorrelation = true);

public static class LinearRegression
{
    public static LinearRegressionResult Calculate(IEnumerable<(decimal X, decimal Y)> points)
    {
        var data = points.ToList();
        if (data.Count < 2)
        {
            throw new InvalidOperationException("At least two points are required.");
        }

        var meanX = data.Average(point => point.X);
        var meanY = data.Average(point => point.Y);
        var sumXX = data.Sum(point => (point.X - meanX) * (point.X - meanX));
        var sumYY = data.Sum(point => (point.Y - meanY) * (point.Y - meanY));
        var sumXY = data.Sum(point => (point.X - meanX) * (point.Y - meanY));
        if (sumXX == 0m)
        {
            throw new InvalidOperationException("Regression requires varying x values.");
        }

        if (sumYY == 0m)
        {
            return new LinearRegressionResult(data.Count, 0m, meanY, 0m, 0m, HasCorrelation: false);
        }

        var slope = sumXY / sumXX;
        var intercept = meanY - slope * meanX;
        var pearson = sumXY / (decimal)Math.Sqrt((double)(sumXX * sumYY));
        return new LinearRegressionResult(data.Count, slope, intercept, pearson * pearson, pearson);
    }
}
