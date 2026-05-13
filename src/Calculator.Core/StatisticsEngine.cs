namespace Calculator.Core;

public sealed record StatisticsResult(
    int Count,
    decimal Sum,
    decimal Mean,
    decimal Median,
    decimal Min,
    decimal Max,
    decimal Variance,
    decimal StandardDeviation);

public static class StatisticsEngine
{
    public static StatisticsResult Calculate(IEnumerable<decimal> values)
    {
        var ordered = values.Order().ToList();
        if (ordered.Count == 0)
        {
            throw new InvalidOperationException("At least one value is required.");
        }

        var sum = ordered.Sum();
        var mean = sum / ordered.Count;
        var median = CalculateMedian(ordered);
        var variance = ordered.Sum(value => (value - mean) * (value - mean)) / ordered.Count;
        var standardDeviation = (decimal)Math.Sqrt((double)variance);

        return new StatisticsResult(
            ordered.Count,
            sum,
            mean,
            median,
            ordered[0],
            ordered[^1],
            variance,
            standardDeviation);
    }

    private static decimal CalculateMedian(IReadOnlyList<decimal> ordered)
    {
        var middle = ordered.Count / 2;
        return ordered.Count % 2 == 1
            ? ordered[middle]
            : (ordered[middle - 1] + ordered[middle]) / 2m;
    }
}
