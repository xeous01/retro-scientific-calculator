using System.Windows;
using System.Windows.Media;

namespace ScientificCalculator.App;

public sealed class PixelText : FrameworkElement
{
    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['0'] = ["111", "101", "101", "101", "101", "101", "111"],
        ['1'] = ["010", "110", "010", "010", "010", "010", "111"],
        ['2'] = ["111", "001", "001", "111", "100", "100", "111"],
        ['3'] = ["111", "001", "001", "111", "001", "001", "111"],
        ['4'] = ["101", "101", "101", "111", "001", "001", "001"],
        ['5'] = ["111", "100", "100", "111", "001", "001", "111"],
        ['6'] = ["111", "100", "100", "111", "101", "101", "111"],
        ['7'] = ["111", "001", "001", "010", "010", "010", "010"],
        ['8'] = ["111", "101", "101", "111", "101", "101", "111"],
        ['9'] = ["111", "101", "101", "111", "001", "001", "111"],
        ['A'] = ["111", "101", "101", "111", "101", "101", "101"],
        ['C'] = ["111", "100", "100", "100", "100", "100", "111"],
        ['D'] = ["110", "101", "101", "101", "101", "101", "110"],
        ['E'] = ["111", "100", "100", "111", "100", "100", "111"],
        ['G'] = ["111", "100", "100", "101", "101", "101", "111"],
        ['I'] = ["111", "010", "010", "010", "010", "010", "111"],
        ['L'] = ["100", "100", "100", "100", "100", "100", "111"],
        ['M'] = ["101", "111", "111", "101", "101", "101", "101"],
        ['N'] = ["101", "111", "111", "111", "111", "111", "101"],
        ['O'] = ["111", "101", "101", "101", "101", "101", "111"],
        ['P'] = ["111", "101", "101", "111", "100", "100", "100"],
        ['R'] = ["110", "101", "101", "110", "101", "101", "101"],
        ['S'] = ["111", "100", "100", "111", "001", "001", "111"],
        ['T'] = ["111", "010", "010", "010", "010", "010", "010"],
        ['X'] = ["101", "101", "101", "010", "101", "101", "101"],
        ['a'] = ["000", "000", "111", "001", "111", "101", "111"],
        ['c'] = ["000", "000", "111", "100", "100", "100", "111"],
        ['e'] = ["000", "000", "111", "101", "111", "100", "111"],
        ['g'] = ["000", "111", "101", "101", "111", "001", "111"],
        ['i'] = ["010", "000", "010", "010", "010", "010", "010"],
        ['l'] = ["010", "010", "010", "010", "010", "010", "010"],
        ['n'] = ["000", "000", "110", "101", "101", "101", "101"],
        ['o'] = ["000", "000", "111", "101", "101", "101", "111"],
        ['p'] = ["000", "000", "111", "101", "111", "100", "100"],
        ['r'] = ["000", "000", "110", "101", "100", "100", "100"],
        ['s'] = ["000", "000", "111", "100", "111", "001", "111"],
        ['t'] = ["010", "010", "111", "010", "010", "010", "011"],
        ['x'] = ["000", "000", "101", "101", "010", "101", "101"],
        ['+'] = ["000", "010", "010", "111", "010", "010", "000"],
        ['-'] = ["000", "000", "000", "111", "000", "000", "000"],
        ['*'] = ["000", "101", "010", "111", "010", "101", "000"],
        ['/'] = ["001", "001", "010", "010", "010", "100", "100"],
        ['='] = ["000", "000", "111", "000", "111", "000", "000"],
        ['.'] = ["000", "000", "000", "000", "000", "110", "110"],
        ['('] = ["001", "010", "100", "100", "100", "010", "001"],
        [')'] = ["100", "010", "001", "001", "001", "010", "100"],
        ['^'] = ["010", "101", "000", "000", "000", "000", "000"],
        ['!'] = ["010", "010", "010", "010", "010", "000", "010"],
        [' '] = ["000", "000", "000", "000", "000", "000", "000"],
    };

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(PixelText),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PixelSizeProperty =
        DependencyProperty.Register(nameof(PixelSize), typeof(double), typeof(PixelText),
            new FrameworkPropertyMetadata(4d, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty PixelGapProperty =
        DependencyProperty.Register(nameof(PixelGap), typeof(double), typeof(PixelText),
            new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty TextAlignmentProperty =
        DependencyProperty.Register(nameof(TextAlignment), typeof(TextAlignment), typeof(PixelText),
            new FrameworkPropertyMetadata(TextAlignment.Left, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotScaleProperty =
        DependencyProperty.Register(nameof(DotScale), typeof(int), typeof(PixelText),
            new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SafePaddingProperty =
        DependencyProperty.Register(nameof(SafePadding), typeof(Thickness), typeof(PixelText),
            new FrameworkPropertyMetadata(new Thickness(4), FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public double PixelSize
    {
        get => (double)GetValue(PixelSizeProperty);
        set => SetValue(PixelSizeProperty, value);
    }

    public double PixelGap
    {
        get => (double)GetValue(PixelGapProperty);
        set => SetValue(PixelGapProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public int DotScale
    {
        get => (int)GetValue(DotScaleProperty);
        set => SetValue(DotScaleProperty, Math.Max(1, value));
    }

    public Thickness SafePadding
    {
        get => (Thickness)GetValue(SafePaddingProperty);
        set => SetValue(SafePaddingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(
            GetTextWidth() + SafePadding.Left + SafePadding.Right,
            GetGlyphHeight() + SafePadding.Top + SafePadding.Bottom);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var brush = Foreground;
        var glow = Foreground.Clone();
        glow.Opacity = 0.15;

        var x = TextAlignment == TextAlignment.Right
            ? Math.Max(SafePadding.Left, ActualWidth - GetTextWidth() - SafePadding.Right)
            : SafePadding.Left;
        var drawableHeight = Math.Max(0, ActualHeight - SafePadding.Top - SafePadding.Bottom);
        var y = SafePadding.Top + Math.Max(0, (drawableHeight - GetGlyphHeight()) / 2);

        foreach (var character in Text)
        {
            var glyph = Glyphs.TryGetValue(character, out var rows)
                ? rows
                : Glyphs.GetValueOrDefault(char.ToUpperInvariant(character), Glyphs[' ']);

            for (var row = 0; row < glyph.Length; row++)
            {
                for (var column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] != '1')
                    {
                        continue;
                    }

                    DrawScaledDot(drawingContext, brush, glow, x, y, column, row);
                }
            }

            x += GetGlyphWidth(glyph) + PixelSize + PixelGap;
        }
    }

    public Brush Foreground { get; set; } = Brushes.Lime;

    private double GetTextWidth()
    {
        if (string.IsNullOrEmpty(Text))
        {
            return 0;
        }

        var width = 0d;
        foreach (var character in Text)
        {
            var glyph = Glyphs.TryGetValue(character, out var rows)
                ? rows
                : Glyphs.GetValueOrDefault(char.ToUpperInvariant(character), Glyphs[' ']);
            width += GetGlyphWidth(glyph) + PixelSize + PixelGap;
        }

        return Math.Max(0, width - PixelSize - PixelGap);
    }

    private double GetGlyphWidth(string[] glyph)
    {
        var columns = glyph[0].Length * DotScale;
        return columns * PixelSize + (columns - 1) * PixelGap;
    }

    private double GetGlyphHeight()
    {
        var rows = 7 * DotScale;
        return rows * PixelSize + (rows - 1) * PixelGap;
    }

    private void DrawScaledDot(
        DrawingContext drawingContext,
        Brush brush,
        Brush glow,
        double originX,
        double originY,
        int glyphColumn,
        int glyphRow)
    {
        for (var y = 0; y < DotScale; y++)
        {
            for (var x = 0; x < DotScale; x++)
            {
                var column = glyphColumn * DotScale + x;
                var row = glyphRow * DotScale + y;
                var rect = new Rect(
                    originX + column * (PixelSize + PixelGap),
                    originY + row * (PixelSize + PixelGap),
                    PixelSize,
                    PixelSize);

                drawingContext.DrawRectangle(glow, null, new Rect(rect.X - 0.7, rect.Y - 0.7, rect.Width + 1.4, rect.Height + 1.4));
                drawingContext.DrawRectangle(brush, null, rect);
            }
        }
    }
}
