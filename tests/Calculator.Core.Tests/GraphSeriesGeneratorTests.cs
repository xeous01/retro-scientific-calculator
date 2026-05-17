using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class GraphSeriesGeneratorTests
{
    [Fact]
    public void Generate_ReturnsEnabledSeriesSamples()
    {
        var generator = new GraphSeriesGenerator();

        var series = generator.Generate([new GraphFunction("x^2")], -1m, 1m, 1m);

        Assert.Single(series);
        Assert.Equal([-1m, 0m, 1m], series[0].Samples.Select(sample => sample.X));
        Assert.Equal([1m, 0m, 1m], series[0].Samples.Select(sample => sample.Y!.Value));
    }

    [Fact]
    public void Generate_LimitsToFourEnabledFunctions()
    {
        var generator = new GraphSeriesGenerator();

        var series = generator.Generate([
            new GraphFunction("x"),
            new GraphFunction("x+1"),
            new GraphFunction("x+2"),
            new GraphFunction("x+3"),
            new GraphFunction("x+4")
        ], 0m, 1m, 1m);

        Assert.Equal(4, series.Count);
    }

    [Fact]
    public void Generate_SkipsDisabledFunctions()
    {
        var generator = new GraphSeriesGenerator();

        var series = generator.Generate([new GraphFunction("x", IsEnabled: false), new GraphFunction("x+1")], 0m, 1m, 1m);

        Assert.Single(series);
        Assert.Equal("x+1", series[0].Expression);
    }

    [Theory]
    [InlineData("1/x", -1, 1, 1)]
    [InlineData("sqrt(x)", -1, 1, 1)]
    [InlineData("log(x)", -1, 1, 1)]
    public void Generate_RepresentsDomainErrorsAsDiscontinuities(string expression, double min, double max, double step)
    {
        var generator = new GraphSeriesGenerator();

        var series = generator.Generate([new GraphFunction(expression)], (decimal)min, (decimal)max, (decimal)step);

        Assert.Contains(series[0].Samples, sample => sample.Y is null);
    }

    [Fact]
    public void GraphViewport_ConvertsWorldToScreen()
    {
        var viewport = new GraphViewport(-10m, 10m, -10m, 10m, 200, 100);

        var center = viewport.WorldToScreen(0m, 0m);

        Assert.Equal(100, center.X);
        Assert.Equal(50, center.Y);
    }

    [Fact]
    public void GraphViewport_ConvertsScreenToWorld()
    {
        var viewport = new GraphViewport(-10m, 10m, -10m, 10m, 200, 100);

        var center = viewport.ScreenToWorld(100, 50);

        Assert.Equal(0m, center.X);
        Assert.Equal(0m, center.Y);
    }

    [Fact]
    public void GraphViewport_PansInWorldUnits()
    {
        var viewport = new GraphViewport(-10m, 10m, -10m, 10m, 200, 100);

        var panned = viewport.Pan(20, 10);

        Assert.Equal(-12m, panned.XMin);
        Assert.Equal(12m, panned.YMax);
    }

    [Fact]
    public void GraphViewport_ZoomsAroundCenter()
    {
        var viewport = new GraphViewport(-10m, 10m, -10m, 10m, 200, 100);

        var zoomed = viewport.Zoom(2m, 0m, 0m);

        Assert.Equal(-5m, zoomed.XMin);
        Assert.Equal(5m, zoomed.XMax);
        Assert.Equal(-5m, zoomed.YMin);
        Assert.Equal(5m, zoomed.YMax);
    }

    [Fact]
    public void GraphViewport_ZoomsSingleAxis()
    {
        var viewport = new GraphViewport(-10m, 10m, -5m, 5m, 200, 100);

        var zoomed = viewport.Zoom(2m, 1m, 0m, 0m);

        Assert.Equal(-5m, zoomed.XMin);
        Assert.Equal(5m, zoomed.XMax);
        Assert.Equal(-5m, zoomed.YMin);
        Assert.Equal(5m, zoomed.YMax);
    }
}
