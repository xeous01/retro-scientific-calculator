namespace ScientificCalculator.Mobile.Services;

public readonly record struct HistoryPanelMetrics(double HeightRequest, double WidthRequest, LayoutOptions HorizontalOptions);

public interface IResponsiveLayoutService
{
    bool UseLandscapeLayout(double width, double height);

    HistoryPanelMetrics GetHistoryPanelMetrics(double width, double height, bool useLandscape);
}

public sealed class ResponsiveLayoutService : IResponsiveLayoutService
{
    public bool UseLandscapeLayout(double width, double height)
    {
        return width > height;
    }

    public HistoryPanelMetrics GetHistoryPanelMetrics(double width, double height, bool useLandscape)
    {
        return new HistoryPanelMetrics(
            Math.Min(useLandscape ? height * 0.78 : 600, height * 0.86),
            useLandscape ? Math.Min(width * 0.72, 620) : -1,
            useLandscape ? LayoutOptions.Center : LayoutOptions.Fill);
    }
}
