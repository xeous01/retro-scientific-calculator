namespace ScientificCalculator.Mobile.Services;

public static class S22UltraBaseline
{
    public const double PortraitWidthDp = 411.0;
    public const double PortraitHeightDp = 882.0;
    public const double LandscapeWidthDp = 882.0;
    public const double LandscapeHeightDp = 411.0;
    public const double PortraitViewportHeightDp = 811.0;
    public const double LandscapeViewportHeightDp = 388.0;
}

public readonly record struct ScaleContext(
    double ScreenWidthDp,
    double ScreenHeightDp,
    double ScaleX,
    double ScaleY,
    double ScaleUniform,
    bool IsLandscape)
{
    public static ScaleContext Identity { get; } = new(
        S22UltraBaseline.PortraitWidthDp,
        S22UltraBaseline.PortraitHeightDp,
        1.0,
        1.0,
        1.0,
        false);

    public static ScaleContext FromScreen(double widthDp, double heightDp)
    {
        if (widthDp <= 0 || heightDp <= 0)
        {
            return Identity;
        }

        var isLandscape = widthDp > heightDp;
        var baseW = isLandscape ? S22UltraBaseline.LandscapeWidthDp : S22UltraBaseline.PortraitWidthDp;
        var baseH = isLandscape ? S22UltraBaseline.LandscapeViewportHeightDp : S22UltraBaseline.PortraitViewportHeightDp;
        var scaleX = widthDp / baseW;
        var scaleY = heightDp / baseH;
        var scaleUniform = Math.Min(scaleX, scaleY);
        return new ScaleContext(widthDp, heightDp, scaleX, scaleY, scaleUniform, isLandscape);
    }
}
