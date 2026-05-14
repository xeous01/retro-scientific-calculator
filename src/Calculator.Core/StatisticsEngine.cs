namespace Calculator.Core;

public sealed record StatisticsResult(
    int Count,
    decimal Sum,
    decimal Mean,
    decimal Median,
    decimal Min,
    decimal Max,
    decimal Variance,
    decimal StandardDeviation,
    decimal Q1,
    decimal Q3,
    decimal Iqr,
    IReadOnlyList<decimal> Mode,
    decimal Range,
    decimal SampleVariance,
    decimal SampleStandardDeviation,
    decimal StandardError,
    decimal Skewness,
    decimal Kurtosis);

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
        var sampleVariance = ordered.Count > 1
            ? ordered.Sum(value => (value - mean) * (value - mean)) / (ordered.Count - 1)
            : 0m;
        var sampleStandardDeviation = (decimal)Math.Sqrt((double)sampleVariance);
        var q1 = CalculateTukeyQuartile(ordered, lowerHalf: true);
        var q3 = CalculateTukeyQuartile(ordered, lowerHalf: false);
        var stdDevDouble = (double)standardDeviation;

        return new StatisticsResult(
            ordered.Count,
            sum,
            mean,
            median,
            ordered[0],
            ordered[^1],
            variance,
            standardDeviation,
            q1,
            q3,
            q3 - q1,
            CalculateMode(ordered),
            ordered[^1] - ordered[0],
            sampleVariance,
            sampleStandardDeviation,
            ordered.Count > 0 ? sampleStandardDeviation / (decimal)Math.Sqrt(ordered.Count) : 0m,
            stdDevDouble == 0d ? 0m : (decimal)ordered.Average(value => Math.Pow((double)(value - mean), 3)) / (decimal)Math.Pow(stdDevDouble, 3),
            stdDevDouble == 0d ? 0m : (decimal)ordered.Average(value => Math.Pow((double)(value - mean), 4)) / (decimal)Math.Pow(stdDevDouble, 4) - 3m);
    }

    private static decimal CalculateMedian(IReadOnlyList<decimal> ordered)
    {
        var middle = ordered.Count / 2;
        return ordered.Count % 2 == 1
            ? ordered[middle]
            : (ordered[middle - 1] + ordered[middle]) / 2m;
    }

    private static decimal CalculateTukeyQuartile(IReadOnlyList<decimal> ordered, bool lowerHalf)
    {
        if (ordered.Count == 1)
        {
            return ordered[0];
        }

        var middle = ordered.Count / 2;
        var half = lowerHalf
            ? ordered.Take(ordered.Count % 2 == 0 ? middle : middle + 1).ToList()
            : ordered.Skip(middle).ToList();
        return CalculateMedian(half);
    }

    private static IReadOnlyList<decimal> CalculateMode(IReadOnlyList<decimal> ordered)
    {
        var groups = ordered.GroupBy(value => value).Select(group => new { Value = group.Key, Count = group.Count() }).ToList();
        var maxCount = groups.Max(group => group.Count);
        return maxCount <= 1 ? [] : groups.Where(group => group.Count == maxCount).Select(group => group.Value).ToList();
    }
}
