using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Rendering;

public enum CalculatorRenderMode
{
    Basic,
    Scientific
}

public enum CalculatorRenderOrientation
{
    Portrait,
    Landscape
}

public sealed record CalculatorRenderState(
    double ViewportWidthDp,
    double ViewportHeightDp,
    CalculatorRenderMode Mode,
    CalculatorRenderOrientation Orientation,
    string Display,
    string Expression,
    string MiniHistoryLine1,
    string MiniHistoryLine2,
    string MiniHistoryLine3,
    string ScientificModeText = "SCI",
    string AngleModeText = "DEG",
    string MemoryIndicatorText = "")
{
    public bool IsLandscape => Orientation == CalculatorRenderOrientation.Landscape;

    public bool IsScientific => Mode == CalculatorRenderMode.Scientific;

    public ScaleContext Scale => ScaleContext.FromScreen(ViewportWidthDp, ViewportHeightDp, IsLandscape);

    public static CalculatorRenderState Create(
        double viewportWidthDp,
        double viewportHeightDp,
        string mode,
        string orientation,
        string display,
        string expression = "",
        string miniHistoryLine1 = "",
        string miniHistoryLine2 = "",
        string miniHistoryLine3 = "")
    {
        var parsedMode = string.Equals(mode, "sci", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mode, "scientific", StringComparison.OrdinalIgnoreCase)
                ? CalculatorRenderMode.Scientific
                : CalculatorRenderMode.Basic;
        var parsedOrientation = string.Equals(orientation, "landscape", StringComparison.OrdinalIgnoreCase)
            ? CalculatorRenderOrientation.Landscape
            : CalculatorRenderOrientation.Portrait;

        return new CalculatorRenderState(
            viewportWidthDp,
            viewportHeightDp,
            parsedMode,
            parsedOrientation,
            display,
            expression,
            miniHistoryLine1,
            miniHistoryLine2,
            miniHistoryLine3);
    }
}
