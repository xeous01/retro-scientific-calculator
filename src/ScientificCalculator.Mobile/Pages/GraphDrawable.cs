using Calculator.Core;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public sealed class GraphDrawable(GraphViewModel viewModel) : IDrawable
{
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        viewModel.Resize(dirtyRect.Width, dirtyRect.Height);
        canvas.FillColor = Colors.Transparent;
        canvas.FillRectangle(dirtyRect);
        DrawGrid(canvas, dirtyRect, viewModel.Viewport);
        DrawSeries(canvas, viewModel.Series, viewModel.Viewport);
    }

    private static void DrawGrid(ICanvas canvas, RectF rect, GraphViewport viewport)
    {
        canvas.StrokeColor = Color.FromArgb("#334D5C");
        canvas.StrokeSize = 1;
        for (var i = 0; i <= 10; i++)
        {
            var x = rect.Left + rect.Width * i / 10f;
            var y = rect.Top + rect.Height * i / 10f;
            canvas.DrawLine(x, rect.Top, x, rect.Bottom);
            canvas.DrawLine(rect.Left, y, rect.Right, y);
        }

        canvas.StrokeColor = Color.FromArgb("#93A1A1");
        canvas.StrokeSize = 2;
        if (viewport.XMin <= 0m && viewport.XMax >= 0m)
        {
            var axis = viewport.WorldToScreen(0m, 0m);
            canvas.DrawLine((float)axis.X, rect.Top, (float)axis.X, rect.Bottom);
        }

        if (viewport.YMin <= 0m && viewport.YMax >= 0m)
        {
            var axis = viewport.WorldToScreen(0m, 0m);
            canvas.DrawLine(rect.Left, (float)axis.Y, rect.Right, (float)axis.Y);
        }

        canvas.FontColor = Color.FromArgb("#DCE6D3");
        canvas.FontSize = 22;
        canvas.DrawString($"{viewport.XMin:G3}", rect.Left + 8, rect.Bottom - 30, HorizontalAlignment.Left);
        canvas.DrawString($"{viewport.XMax:G3}", rect.Right - 90, rect.Bottom - 30, HorizontalAlignment.Left);
    }

    private static void DrawSeries(ICanvas canvas, IReadOnlyList<GraphSeries> series, GraphViewport viewport)
    {
        foreach (var item in series)
        {
            canvas.StrokeColor = Color.FromArgb(item.Color);
            canvas.StrokeSize = 4;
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
}
