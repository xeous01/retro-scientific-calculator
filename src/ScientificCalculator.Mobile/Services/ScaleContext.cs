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
        => FromScreen(widthDp, heightDp, widthDp > heightDp);

    // near-square 큰 화면(zfold inner 등)은 width>height라도 레이아웃이 portrait를 유지한다
    // (ShouldUseLandscapeLayout: 큰 화면 + width/height<1.1이면 portrait). 스케일 baseline도
    // 레이아웃과 동일한 isLandscape를 따라야 한다. width>height만으로 landscape baseline을 쓰면
    // portrait 레이아웃인데 landscape viewport(388dp)로 ScaleY를 계산해 PortraitDisplayHeight가
    // 약 2배로 부풀고(LCD 과대) 키가 납작해진다. 호출 측이 레이아웃 판정을 그대로 넘긴다.
    public static ScaleContext FromScreen(double widthDp, double heightDp, bool isLandscape)
    {
        if (widthDp <= 0 || heightDp <= 0)
        {
            return Identity;
        }

        var baseW = isLandscape ? S22UltraBaseline.LandscapeWidthDp : S22UltraBaseline.PortraitWidthDp;
        var baseH = isLandscape ? S22UltraBaseline.LandscapeViewportHeightDp : S22UltraBaseline.PortraitViewportHeightDp;
        var scaleX = widthDp / baseW;
        var scaleY = heightDp / baseH;
        var scaleUniform = Math.Min(scaleX, scaleY);
        return new ScaleContext(widthDp, heightDp, scaleX, scaleY, scaleUniform, isLandscape);
    }
}
