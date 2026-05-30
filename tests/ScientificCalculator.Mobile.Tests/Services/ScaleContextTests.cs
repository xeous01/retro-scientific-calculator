using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests.Services;

public sealed class ScaleContextTests
{
    [Fact]
    public void S22UltraPortraitYieldsUnitScale()
    {
        var ctx = ScaleContext.FromScreen(
            S22UltraBaseline.PortraitWidthDp,
            S22UltraBaseline.PortraitViewportHeightDp);

        Assert.False(ctx.IsLandscape);
        Assert.Equal(1.0, ctx.ScaleX, 6);
        Assert.Equal(1.0, ctx.ScaleY, 6);
        Assert.Equal(1.0, ctx.ScaleUniform, 6);
    }

    [Fact]
    public void S22UltraLandscapeYieldsUnitScale()
    {
        var ctx = ScaleContext.FromScreen(
            S22UltraBaseline.LandscapeWidthDp,
            S22UltraBaseline.LandscapeViewportHeightDp);

        Assert.True(ctx.IsLandscape);
        Assert.Equal(1.0, ctx.ScaleX, 6);
        Assert.Equal(1.0, ctx.ScaleY, 6);
        Assert.Equal(1.0, ctx.ScaleUniform, 6);
    }

    [Fact]
    public void WiderScreenStretchesXIndependentlyFromY()
    {
        // S22 Ultra MAUI portrait viewport baseline is 411 x 811. Widening to 600 x 811 should
        // only affect ScaleX, leaving ScaleY at 1.0.
        var ctx = ScaleContext.FromScreen(600, S22UltraBaseline.PortraitViewportHeightDp);

        Assert.False(ctx.IsLandscape);
        Assert.Equal(600.0 / 411.0, ctx.ScaleX, 6);
        Assert.Equal(1.0, ctx.ScaleY, 6);
        Assert.Equal(1.0, ctx.ScaleUniform, 6);
    }

    [Fact]
    public void TallerScreenStretchesYIndependentlyFromX()
    {
        var ctx = ScaleContext.FromScreen(S22UltraBaseline.PortraitWidthDp, 1000);

        Assert.False(ctx.IsLandscape);
        Assert.Equal(1.0, ctx.ScaleX, 6);
        Assert.Equal(1000.0 / S22UltraBaseline.PortraitViewportHeightDp, ctx.ScaleY, 6);
        Assert.Equal(1.0, ctx.ScaleUniform, 6);
    }

    [Fact]
    public void SmallerScreenShrinksBothAxesAndUniformTakesMinimum()
    {
        var ctx = ScaleContext.FromScreen(360, 800);

        Assert.Equal(360.0 / 411.0, ctx.ScaleX, 6);
        Assert.Equal(800.0 / S22UltraBaseline.PortraitViewportHeightDp, ctx.ScaleY, 6);
        Assert.Equal(Math.Min(ctx.ScaleX, ctx.ScaleY), ctx.ScaleUniform, 6);
    }

    [Theory]
    [InlineData(0, 800)]
    [InlineData(411, 0)]
    [InlineData(-1, -1)]
    public void NonPositiveScreenSizeFallsBackToIdentity(double width, double height)
    {
        var ctx = ScaleContext.FromScreen(width, height);

        Assert.Equal(ScaleContext.Identity, ctx);
    }
}
