using Microsoft.Maui.Graphics;

namespace ScientificCalculator.Mobile;

public sealed class SevenSegmentDisplay : GraphicsView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(SevenSegmentDisplay),
        "0",
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty DigitColorProperty = BindableProperty.Create(
        nameof(DigitColor),
        typeof(Color),
        typeof(SevenSegmentDisplay),
        Color.FromArgb("#232622"),
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty GhostColorProperty = BindableProperty.Create(
        nameof(GhostColor),
        typeof(Color),
        typeof(SevenSegmentDisplay),
        Color.FromArgb("#A4A799"),
        propertyChanged: OnVisualPropertyChanged);

    public SevenSegmentDisplay()
    {
        Drawable = new SevenSegmentDrawable(this);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Color DigitColor
    {
        get => (Color)GetValue(DigitColorProperty);
        set => SetValue(DigitColorProperty, value);
    }

    public Color GhostColor
    {
        get => (Color)GetValue(GhostColorProperty);
        set => SetValue(GhostColorProperty, value);
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((SevenSegmentDisplay)bindable).Invalidate();
    }

    private sealed class SevenSegmentDrawable(SevenSegmentDisplay owner) : IDrawable
    {
        private const int Top = 0;
        private const int UpperLeft = 1;
        private const int UpperRight = 2;
        private const int Middle = 3;
        private const int LowerLeft = 4;
        private const int LowerRight = 5;
        private const int Bottom = 6;

        private static readonly Dictionary<char, int[]> Segments = new()
        {
            ['0'] = [Top, UpperLeft, UpperRight, LowerLeft, LowerRight, Bottom],
            ['1'] = [UpperRight, LowerRight],
            ['2'] = [Top, UpperRight, Middle, LowerLeft, Bottom],
            ['3'] = [Top, UpperRight, Middle, LowerRight, Bottom],
            ['4'] = [UpperLeft, UpperRight, Middle, LowerRight],
            ['5'] = [Top, UpperLeft, Middle, LowerRight, Bottom],
            ['6'] = [Top, UpperLeft, Middle, LowerLeft, LowerRight, Bottom],
            ['7'] = [Top, UpperRight, LowerRight],
            ['8'] = [Top, UpperLeft, UpperRight, Middle, LowerLeft, LowerRight, Bottom],
            ['9'] = [Top, UpperLeft, UpperRight, Middle, LowerRight, Bottom],
            ['-'] = [Middle],
            ['−'] = [Middle],
        };

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (ContainsUnsupportedCharacters(owner.Text))
            {
                canvas.Antialias = true;
                canvas.FontColor = owner.DigitColor;
                canvas.FontSize = Math.Min(dirtyRect.Height * 0.62f, dirtyRect.Width * 0.18f);
                canvas.DrawString(owner.Text, dirtyRect.Left + 10f, dirtyRect.Top, dirtyRect.Width - 20f, dirtyRect.Height - 4f, HorizontalAlignment.Right, VerticalAlignment.Bottom);
                return;
            }

            var lines = Normalize(owner.Text);
            canvas.Antialias = true;

            var measuredUnits = lines.Max(MeasureUnits);
            var longestLineLength = lines.Max(line => line.Length);
            var minimumUnits = longestLineLength <= 2 ? 2.45f : longestLineLength <= 5 ? 3.35f : longestLineLength <= 8 ? 4.05f : 4.6f;
            var rowHeight = dirtyRect.Height / lines.Count;
            const float horizontalPadding = 10f;
            var availableWidth = Math.Max(1f, dirtyRect.Width - (horizontalPadding * 2f));
            var unit = Math.Min(rowHeight * 0.72f, availableWidth / Math.Max(minimumUnits, measuredUnits));
            var digitWidth = unit * 0.58f;
            var digitHeight = unit;
            var gap = unit * 0.11f;
            var lineY = lines.Count == 1
                ? dirtyRect.Bottom - digitHeight - 4f
                : dirtyRect.Bottom - (digitHeight * lines.Count) - (gap * (lines.Count - 1)) - 4f;

            foreach (var line in lines)
            {
                var totalWidth = MeasureUnits(line) * unit;
                var startX = dirtyRect.Right - totalWidth - horizontalPadding;

                foreach (var c in line)
                {
                    if (c is ',' or '.')
                    {
                        DrawDot(canvas, startX + gap * 0.8f, lineY + digitHeight - gap * 0.35f, unit, c == ',');
                        startX += unit * 0.18f;
                        continue;
                    }

                    DrawDigit(canvas, c, startX, lineY, digitWidth, digitHeight);
                    startX += digitWidth + gap;
                }

                lineY += digitHeight + gap;
            }
        }

        private static IReadOnlyList<string> Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return ["0"];
            }

            if (text.Contains('.'))
            {
                return [text.Length > 12 ? text[..12] : text];
            }

            if (text.Length <= 12)
            {
                return [text];
            }

            if (text.Length <= 24)
            {
                var firstLineLength = text.Length - 12;
                return [text[..firstLineLength], text[firstLineLength..]];
            }

            return [text[..12], text[12..24]];
        }

        private static bool ContainsUnsupportedCharacters(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            return text.Any(c => !char.IsDigit(c) && c is not '.' and not ',' and not '-' and not '−');
        }

        private static float MeasureUnits(string text)
        {
            var units = 0f;
            foreach (var c in text)
            {
                units += c is ',' or '.' ? 0.18f : 0.68f;
            }

            return Math.Max(units, 1f);
        }

        private void DrawDigit(ICanvas canvas, char value, float x, float y, float width, float height)
        {
            var activeSegments = Segments.TryGetValue(value, out var segments) ? segments : Segments['0'];
            var thickness = Math.Max(4f, width * 0.13f);
            var slant = thickness * 0.55f;

            for (var i = 0; i <= Bottom; i++)
            {
                canvas.FillColor = activeSegments.Contains(i) ? owner.DigitColor : WithAlpha(owner.GhostColor, 0.13f);
                var path = SegmentPath(i, x, y, width, height, thickness, slant);
                canvas.FillPath(path);
            }
        }

        private static PathF SegmentPath(int segment, float x, float y, float w, float h, float t, float s)
        {
            return segment switch
            {
                Top => Horizontal(x + t, y, w - (2 * t), t, s),
                Middle => Horizontal(x + t, y + (h / 2f) - (t / 2f), w - (2 * t), t, s),
                Bottom => Horizontal(x + t, y + h - t, w - (2 * t), t, s),
                UpperLeft => Vertical(x, y + t, t, (h / 2f) - t, s),
                UpperRight => Vertical(x + w - t, y + t, t, (h / 2f) - t, s),
                LowerLeft => Vertical(x, y + (h / 2f), t, (h / 2f) - t, s),
                LowerRight => Vertical(x + w - t, y + (h / 2f), t, (h / 2f) - t, s),
                _ => new PathF(),
            };
        }

        private static PathF Horizontal(float x, float y, float w, float h, float s)
        {
            var path = new PathF();
            path.MoveTo(x + s, y);
            path.LineTo(x + w - s, y);
            path.LineTo(x + w, y + (h / 2f));
            path.LineTo(x + w - s, y + h);
            path.LineTo(x + s, y + h);
            path.LineTo(x, y + (h / 2f));
            path.Close();
            return path;
        }

        private static PathF Vertical(float x, float y, float w, float h, float s)
        {
            var path = new PathF();
            path.MoveTo(x + (w / 2f), y);
            path.LineTo(x + w, y + s);
            path.LineTo(x + w, y + h - s);
            path.LineTo(x + (w / 2f), y + h);
            path.LineTo(x, y + h - s);
            path.LineTo(x, y + s);
            path.Close();
            return path;
        }

        private void DrawDot(ICanvas canvas, float x, float y, float unit, bool comma)
        {
            canvas.FillColor = owner.DigitColor;
            var radius = Math.Max(3.2f, unit * 0.045f);
            canvas.FillCircle(x, y, radius);
            if (comma)
            {
                canvas.FillRoundedRectangle(x - radius * 0.2f, y + radius * 0.5f, radius * 0.55f, radius * 2.4f, radius * 0.25f);
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.Red, color.Green, color.Blue, alpha);
        }
    }
}
