using System.Globalization;
using Calculator.Core;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public sealed class GraphDrawable(GraphViewModel viewModel) : IDrawable
{
    private const int TargetGridLines = 8;
    private const float LegendSwatchSize = 7f;
    private const float LegendRowHeight = 18f;
    private const float LegendPadding = 8f;
    private const float LegendCornerRadius = 6f;
    private const float TraceMarkerRadius = 5f;
    private const float TraceBubblePadding = 8f;
    private const float TraceBubbleHeight = 42f;
    private const float TraceBubbleCornerRadius = 8f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.Transparent;
        canvas.FillRectangle(dirtyRect);
        DrawGrid(canvas, dirtyRect);
        DrawSeries(canvas);
        DrawTrace(canvas, dirtyRect);
        DrawLegend(canvas, dirtyRect);
    }

    private void DrawGrid(ICanvas canvas, RectF rect)
    {
        var viewport = viewModel.Viewport;
        var xTicks = GetTicks(viewport.XMin, viewport.XMax);
        var yTicks = GetTicks(viewport.YMin, viewport.YMax);
        canvas.StrokeColor = viewModel.GridColor;
        canvas.StrokeSize = 1;
        foreach (var tick in xTicks)
        {
            var screen = viewport.WorldToScreen(tick.Value, viewport.YMin);
            var x = (float)screen.X;
            canvas.DrawLine(x, rect.Top, x, rect.Bottom);
        }

        foreach (var tick in yTicks)
        {
            var screen = viewport.WorldToScreen(viewport.XMin, tick.Value);
            var y = (float)screen.Y;
            canvas.DrawLine(rect.Left, y, rect.Right, y);
        }

        canvas.StrokeColor = viewModel.AxisColor;
        canvas.StrokeSize = 2;
        if (viewport.XMin <= 0m && viewport.XMax >= 0m)
        {
            var origin = viewport.WorldToScreen(0m, viewport.YMin);
            canvas.DrawLine((float)origin.X, rect.Top, (float)origin.X, rect.Bottom);
        }

        if (viewport.YMin <= 0m && viewport.YMax >= 0m)
        {
            var origin = viewport.WorldToScreen(viewport.XMin, 0m);
            canvas.DrawLine(rect.Left, (float)origin.Y, rect.Right, (float)origin.Y);
        }

        DrawGridLabels(canvas, rect, viewport, xTicks, yTicks);
    }

    private void DrawGridLabels(ICanvas canvas, RectF rect, GraphViewport viewport, IReadOnlyList<GraphTick> xTicks, IReadOnlyList<GraphTick> yTicks)
    {
        canvas.FontColor = viewModel.AxisLabelColor;
        canvas.FontSize = 11;

        foreach (var tick in xTicks)
        {
            var screen = viewport.WorldToScreen(tick.Value, viewport.YMin);
            var screenX = (float)screen.X;

            canvas.DrawString(
                viewModel.FormatXAxisTick(tick.Value),
                screenX + 2,
                rect.Bottom - 14,
                60,
                12,
                HorizontalAlignment.Left,
                VerticalAlignment.Top);
        }

        foreach (var tick in yTicks)
        {
            var screen = viewport.WorldToScreen(viewport.XMin, tick.Value);
            var screenY = (float)screen.Y;

            canvas.DrawString(
                FormatTick(tick.Value, tick.Step),
                rect.Left + 4,
                screenY - 14,
                60,
                12,
                HorizontalAlignment.Left,
                VerticalAlignment.Top);
        }
    }

    private void DrawSeries(ICanvas canvas)
    {
        var viewport = viewModel.Viewport;
        foreach (var item in viewModel.Series)
        {
            canvas.StrokeColor = Color.FromArgb(item.Color);
            canvas.StrokeSize = 3;
            ScreenPoint? previous = null;
            foreach (var sample in item.Samples)
            {
                if (sample.Y is null)
                {
                    previous = null;
                    continue;
                }

                var current = viewport.WorldToScreen(sample.X, sample.Y.Value);
                if (previous is not null)
                {
                    canvas.DrawLine((float)previous.X, (float)previous.Y, (float)current.X, (float)current.Y);
                }

                previous = current;
            }
        }
    }

    private void DrawLegend(ICanvas canvas, RectF rect)
    {
        var activeSeries = viewModel.Series.ToList();
        if (activeSeries.Count == 0)
        {
            return;
        }

        canvas.FontSize = 12;
        canvas.FontColor = viewModel.LegendTextColor;
        var maxLabelWidth = 0f;
        foreach (var series in activeSeries)
        {
            var size = canvas.GetStringSize(series.Expression, Microsoft.Maui.Graphics.Font.Default, 12);
            if (size.Width > maxLabelWidth)
            {
                maxLabelWidth = size.Width;
            }
        }

        var boxWidth = LegendPadding * 2 + LegendSwatchSize + 6 + maxLabelWidth;
        var boxHeight = LegendPadding * 2 + LegendRowHeight * activeSeries.Count;
        var boxX = rect.Right - boxWidth - 8;
        var boxY = rect.Top + 8;

        canvas.FillColor = viewModel.LegendBackgroundColor;
        canvas.Alpha = 0.92f;
        canvas.FillRoundedRectangle(boxX, boxY, boxWidth, boxHeight, LegendCornerRadius);
        canvas.Alpha = 1f;
        canvas.StrokeColor = viewModel.AxisColor;
        canvas.StrokeSize = 1;
        canvas.DrawRoundedRectangle(boxX, boxY, boxWidth, boxHeight, LegendCornerRadius);

        for (var i = 0; i < activeSeries.Count; i++)
        {
            var series = activeSeries[i];
            var rowY = boxY + LegendPadding + i * LegendRowHeight;
            var swatchY = rowY + (LegendRowHeight - LegendSwatchSize) / 2f;
            canvas.FillColor = Color.FromArgb(series.Color);
            canvas.FillRectangle(boxX + LegendPadding, swatchY, LegendSwatchSize, LegendSwatchSize);
            canvas.FontColor = viewModel.LegendTextColor;
            canvas.DrawString(
                series.Expression,
                boxX + LegendPadding + LegendSwatchSize + 6,
                rowY,
                maxLabelWidth,
                LegendRowHeight,
                HorizontalAlignment.Left,
                VerticalAlignment.Center);
        }
    }

    private void DrawTrace(ICanvas canvas, RectF rect)
    {
        if (!viewModel.IsTraceOverlayEnabled || !viewModel.IsTraceVisible || string.IsNullOrWhiteSpace(viewModel.TraceText))
        {
            return;
        }

        var x = (float)viewModel.TraceScreenX;
        var y = (float)viewModel.TraceScreenY;
        if (x < rect.Left || x > rect.Right || y < rect.Top || y > rect.Bottom)
        {
            return;
        }

        var traceColor = Color.FromArgb(viewModel.TraceColor);
        canvas.StrokeColor = traceColor;
        canvas.StrokeSize = 1.2f;
        canvas.Alpha = 0.55f;
        canvas.DrawLine(x, rect.Top, x, rect.Bottom);
        canvas.Alpha = 1f;

        canvas.FillColor = traceColor;
        canvas.FillCircle(x, y, TraceMarkerRadius);
        canvas.StrokeColor = Colors.White.WithAlpha(0.92f);
        canvas.StrokeSize = 1.5f;
        canvas.DrawCircle(x, y, TraceMarkerRadius + 1.5f);

        canvas.FontSize = 11;
        var label = viewModel.TraceText;
        var size = canvas.GetStringSize(label, Microsoft.Maui.Graphics.Font.Default, 11);
        var bubbleWidth = Math.Min(Math.Max(size.Width + TraceBubblePadding * 2, 116), rect.Width - 12);
        var bubbleX = x + 10;
        var bubbleY = y - TraceBubbleHeight - 12;
        if (bubbleX + bubbleWidth > rect.Right - 6)
        {
            bubbleX = x - bubbleWidth - 10;
        }

        if (bubbleX < rect.Left + 6)
        {
            bubbleX = rect.Left + 6;
        }

        if (bubbleY < rect.Top + 6)
        {
            bubbleY = y + 12;
        }

        if (bubbleY + TraceBubbleHeight > rect.Bottom - 6)
        {
            bubbleY = rect.Bottom - TraceBubbleHeight - 6;
        }

        canvas.FillColor = viewModel.LegendBackgroundColor;
        canvas.Alpha = 0.96f;
        canvas.FillRoundedRectangle(bubbleX, bubbleY, bubbleWidth, TraceBubbleHeight, TraceBubbleCornerRadius);
        canvas.Alpha = 1f;
        canvas.StrokeColor = traceColor;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(bubbleX, bubbleY, bubbleWidth, TraceBubbleHeight, TraceBubbleCornerRadius);
        canvas.FontColor = viewModel.LegendTextColor;
        canvas.DrawString(
            label,
            bubbleX + TraceBubblePadding,
            bubbleY + 3,
            bubbleWidth - TraceBubblePadding * 2,
            TraceBubbleHeight - 6,
            HorizontalAlignment.Left,
            VerticalAlignment.Center);
    }

    private static IReadOnlyList<GraphTick> GetTicks(decimal min, decimal max)
    {
        if (max <= min)
        {
            return [];
        }

        var range = (double)(max - min);
        if (!double.IsFinite(range) || range <= 0)
        {
            return [];
        }

        var step = GetNiceStep(range / TargetGridLines);
        var first = Math.Ceiling((double)min / step) * step;
        var ticks = new List<GraphTick>();
        for (var value = first; value <= (double)max + step * 0.25 && ticks.Count < 30; value += step)
        {
            if (value < (double)min - step * 0.25)
            {
                continue;
            }

            ticks.Add(new GraphTick((decimal)value, step));
        }

        return ticks;
    }

    private static double GetNiceStep(double rawStep)
    {
        if (!double.IsFinite(rawStep) || rawStep <= 0)
        {
            return 1;
        }

        var exponent = Math.Floor(Math.Log10(rawStep));
        var magnitude = Math.Pow(10, exponent);
        var normalized = rawStep / magnitude;
        var niceNormalized = normalized switch
        {
            <= 1 => 1,
            <= 2 => 2,
            <= 5 => 5,
            _ => 10,
        };
        return niceNormalized * magnitude;
    }

    private static string FormatTick(decimal value, double step)
    {
        var decimals = step >= 1 ? 0 : Math.Min(4, Math.Max(0, (int)Math.Ceiling(-Math.Log10(step)) + 1));
        var rounded = Math.Round(value, decimals);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        return rounded.ToString(decimals == 0 ? "0" : "0." + new string('#', decimals), CultureInfo.InvariantCulture);
    }

    private readonly record struct GraphTick(decimal Value, double Step);
}
