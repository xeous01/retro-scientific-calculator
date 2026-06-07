using ScientificCalculator.Mobile.Services;
using SkiaSharp;

namespace ScientificCalculator.Mobile.Rendering;

public sealed class CalculatorSkiaRenderer
{
    private static readonly SKColor PageBackground = SKColor.Parse("#111812");
    private static readonly SKColor OuterShell = SKColor.Parse("#31513D");
    private static readonly SKColor OuterStroke = SKColor.Parse("#17291F");
    private static readonly SKColor InnerShell = SKColor.Parse("#263A2D");
    private static readonly SKColor InnerStroke = SKColor.Parse("#203025");
    private static readonly SKColor DisplayFrame = SKColor.Parse("#1B2B20");
    private static readonly SKColor DisplayStroke = SKColor.Parse("#0E1A13");
    private static readonly SKColor DisplayGlass = SKColor.Parse("#AEC49A");
    private static readonly SKColor DisplayText = SKColor.Parse("#343633");
    private static readonly SKColor ButtonNumber = SKColor.Parse("#D8D0B8");
    private static readonly SKColor ButtonFunction = SKColor.Parse("#6F7E66");
    private static readonly SKColor ButtonOperator = SKColor.Parse("#A15C3D");
    private static readonly SKColor ButtonAccent = SKColor.Parse("#B08E47");
    private static readonly SKColor ButtonScientific = SKColor.Parse("#4F6376");
    private static readonly SKColor ButtonEqual = SKColor.Parse("#C66F39");
    private static readonly SKColor ButtonTextDark = SKColor.Parse("#2F302D");
    private static readonly SKColor ButtonTextLight = SKColor.Parse("#F3F1E8");
    private static readonly SKColor Shadow = new(0, 0, 0, 90);

    public void Render(SKCanvas canvas, CalculatorRenderState state, int pixelWidth, int pixelHeight, float density = 1f)
    {
        canvas.Clear(PageBackground);
        canvas.Save();
        canvas.Scale(density);

        var width = pixelWidth / density;
        var height = pixelHeight / density;
        var scale = state.Scale;
        var shellRect = new SKRect(0, 0, width, height);

        DrawShadowRoundRect(canvas, shellRect, (float)(S22UltraSizing.OuterShellCornerRadiusDp * scale.ScaleUniform), 0, (float)(S22UltraSizing.OuterShadowOffsetYDp * scale.ScaleUniform), (float)(S22UltraSizing.OuterShadowRadiusDp * scale.ScaleUniform));
        DrawRoundRect(canvas, shellRect, OuterShell, OuterStroke, (float)(S22UltraSizing.OuterShellStrokeThicknessDp * scale.ScaleUniform), (float)(S22UltraSizing.OuterShellCornerRadiusDp * scale.ScaleUniform));

        var outerPad = (float)(S22UltraSizing.OuterShellPaddingDp * scale.ScaleUniform);
        var innerRect = Inset(shellRect, outerPad);
        DrawRoundRect(canvas, innerRect, InnerShell, InnerStroke, (float)(S22UltraSizing.InnerShellStrokeThicknessDp * scale.ScaleUniform), (float)(S22UltraSizing.InnerShellCornerRadiusDp * scale.ScaleUniform));

        var innerPad = (float)(S22UltraSizing.InnerShellPaddingDp * scale.ScaleUniform);
        var contentRect = Inset(innerRect, innerPad);
        if (state.IsLandscape)
        {
            DrawLandscape(canvas, state, contentRect);
        }
        else
        {
            DrawPortrait(canvas, state, contentRect);
        }

        canvas.Restore();
    }

    public SKBitmap RenderBitmap(CalculatorRenderState state, int pixelWidth, int pixelHeight, float density = 1f)
    {
        var bitmap = new SKBitmap(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        Render(canvas, state, pixelWidth, pixelHeight, density);
        return bitmap;
    }

    public void SavePng(CalculatorRenderState state, string path, int pixelWidth, int pixelHeight, float density = 1f)
    {
        using var bitmap = RenderBitmap(state, pixelWidth, pixelHeight, density);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None);
        data.SaveTo(stream);
    }

    private static void DrawPortrait(SKCanvas canvas, CalculatorRenderState state, SKRect content)
    {
        var scale = state.Scale;
        var displayHeight = (float)(S22UltraSizing.PortraitDisplayHeightDp * scale.ScaleY);
        var rowGap = (float)(S22UltraSizing.PortraitKeypadRowGapDp * scale.ScaleY);
        var colGap = (float)(S22UltraSizing.PortraitKeypadColumnGapDp * scale.ScaleX);
        var displayRect = new SKRect(content.Left, content.Top, content.Right, content.Top + displayHeight);
        DrawDisplay(canvas, state, displayRect);

        var scientificRows = state.IsScientific ? 2 : 0;
        var visibleRows = 1 + scientificRows + 7;
        var keypadTop = displayRect.Bottom + rowGap;
        var buttonHeight = Math.Max(1, (content.Bottom - keypadTop - ((visibleRows - 1) * rowGap)) / visibleRows);

        var y = keypadTop;
        DrawButtonRow(canvas, ToolbarKeys(state), content.Left, y, content.Width, buttonHeight, colGap, ButtonFunction, (float)(S22UltraSizing.PortraitToolbarFontSizeDp * scale.ScaleY), ButtonTextLight);
        y += buttonHeight + rowGap;

        if (state.IsScientific)
        {
            DrawButtonRow(canvas, new[] { "sin", "cos", "tan", "log", "ln" }, content.Left, y, content.Width, buttonHeight, colGap, ButtonScientific, (float)(S22UltraSizing.PortraitScientificKeyFontSizeDp * scale.ScaleY), ButtonTextLight);
            y += buttonHeight + rowGap;
            DrawButtonRow(canvas, new[] { "2ND", "x²", "1/x", "!", "ANS" }, content.Left, y, content.Width, buttonHeight, colGap, ButtonScientific, (float)(S22UltraSizing.PortraitScientificKeyFontSizeDp * scale.ScaleY), ButtonTextLight);
            y += buttonHeight + rowGap;
        }

        foreach (var row in PortraitKeyRows())
        {
            DrawButtonRow(canvas, row, content.Left, y, content.Width, buttonHeight, colGap, ButtonNumber, (float)(S22UltraSizing.KeyNumberFontSizeDp * scale.ScaleY), ButtonTextDark);
            y += buttonHeight + rowGap;
        }
    }

    private static void DrawLandscape(SKCanvas canvas, CalculatorRenderState state, SKRect content)
    {
        var scale = state.Scale;
        var displayHeight = (float)(S22UltraSizing.LandscapeDisplayHeightDp * scale.ScaleY);
        var rowGap = (float)(S22UltraSizing.LandscapeKeypadRowGapDp * scale.ScaleY);
        var colGap = (float)(S22UltraSizing.LandscapeKeypadColumnGapDp * scale.ScaleX);
        var displayRect = new SKRect(content.Left, content.Top, content.Right, content.Top + displayHeight);
        DrawDisplay(canvas, state, displayRect);

        var y = displayRect.Bottom + (float)(S22UltraSizing.LandscapeLayoutAGapDp * scale.ScaleUniform);
        var rows = state.IsScientific ? LandscapeScientificRows(state) : LandscapeBasicRows(state);
        var buttonHeight = Math.Max(1, (content.Bottom - y - ((rows.Length - 1) * rowGap)) / rows.Length);
        foreach (var row in rows)
        {
            DrawButtonRow(canvas, row, content.Left, y, content.Width, buttonHeight, colGap, ButtonNumber, (float)(S22UltraSizing.LandscapeKeyNumberFontSizeDp * scale.ScaleY), ButtonTextDark);
            y += buttonHeight + rowGap;
        }
    }

    private static void DrawDisplay(SKCanvas canvas, CalculatorRenderState state, SKRect rect)
    {
        var scale = state.Scale;
        DrawShadowRoundRect(canvas, rect, (float)(S22UltraSizing.DisplayFrameCornerRadiusDp * scale.ScaleUniform), 0, (float)(S22UltraSizing.DisplayShadowOffsetYDp * scale.ScaleUniform), (float)(S22UltraSizing.DisplayShadowRadiusDp * scale.ScaleUniform));
        DrawRoundRect(canvas, rect, DisplayFrame, DisplayStroke, (float)(S22UltraSizing.DisplayFrameStrokeThicknessDp * scale.ScaleUniform), (float)(S22UltraSizing.DisplayFrameCornerRadiusDp * scale.ScaleUniform));

        var framePad = (float)(S22UltraSizing.DisplayFramePaddingDp * scale.ScaleUniform);
        var glass = Inset(rect, framePad);
        DrawRoundRect(canvas, glass, DisplayGlass, DisplayStroke, (float)(S22UltraSizing.DisplayInnerStrokeThicknessDp * scale.ScaleUniform), (float)(S22UltraSizing.DisplayGlassCornerRadiusDp * scale.ScaleUniform));

        var content = Inset(glass, 10);
        using var thinPaint = new SKPaint { Color = DisplayText.WithAlpha(160), StrokeWidth = Math.Max(1f, (float)state.Scale.ScaleUniform), IsAntialias = true };
        if (!state.IsLandscape)
        {
            DrawText(canvas, state.MiniHistoryLine1, content.Left, content.Top + (float)(18 * scale.ScaleY), (float)(S22UltraSizing.LcdMiniHistoryFontSizeDp * scale.ScaleY), DisplayText.WithAlpha(170), SKTextAlign.Left);
            DrawText(canvas, state.MiniHistoryLine2, content.Left, content.Top + (float)(34 * scale.ScaleY), (float)(S22UltraSizing.LcdMiniHistoryFontSizeDp * scale.ScaleY), DisplayText.WithAlpha(150), SKTextAlign.Left);
            DrawText(canvas, state.Expression, content.Left, content.Top + (float)(72 * scale.ScaleY), (float)(S22UltraSizing.LcdExpressionFontSizeDp * scale.ScaleY), DisplayText.WithAlpha(190), SKTextAlign.Left);
            var dividerY = content.Top + (float)(100 * scale.ScaleY);
            canvas.DrawLine(content.Left, dividerY, content.Right, dividerY, thinPaint);
            DrawText(canvas, state.Display, content.Right - 4, glass.Bottom - (float)(18 * scale.ScaleY), (float)(38 * scale.ScaleY), DisplayText, SKTextAlign.Right);
        }
        else
        {
            DrawText(canvas, state.Expression, content.Left, content.Top + (float)(30 * scale.ScaleY), (float)(S22UltraSizing.LcdExpressionFontSizeDp * scale.ScaleY), DisplayText.WithAlpha(190), SKTextAlign.Left);
            var dividerY = content.Top + content.Height * 0.49f;
            canvas.DrawLine(content.Left, dividerY, content.Right, dividerY, thinPaint);
            DrawText(canvas, state.Display, content.Right - 4, glass.Bottom - (float)(13 * scale.ScaleY), (float)(34 * scale.ScaleY), DisplayText, SKTextAlign.Right);
        }
    }

    private static void DrawButtonRow(SKCanvas canvas, IReadOnlyList<string> labels, float x, float y, float width, float height, float gap, SKColor fallbackFill, float fontSize, SKColor fallbackText)
    {
        var buttonWidth = (width - ((labels.Count - 1) * gap)) / labels.Count;
        for (var i = 0; i < labels.Count; i++)
        {
            var label = labels[i];
            var rect = new SKRect(x + (i * (buttonWidth + gap)), y, x + (i * (buttonWidth + gap)) + buttonWidth, y + height);
            var fill = GetButtonFill(label, fallbackFill);
            var text = fill == ButtonNumber ? ButtonTextDark : fallbackText;
            DrawShadowRoundRect(canvas, rect, 12, 0, 2.5f, 2.5f);
            DrawRoundRect(canvas, rect, fill, SKColors.Black.WithAlpha(80), 1.2f, 12);
            DrawText(canvas, label, rect.MidX, rect.MidY + (fontSize * 0.35f), fontSize, text, SKTextAlign.Center, bold: label.Length <= 3);
        }
    }

    private static string[] ToolbarKeys(CalculatorRenderState state)
        => new[] { state.ScientificModeText, state.AngleModeText, "HIST", "MEMO", "SET" };

    private static string[][] PortraitKeyRows()
        => new[]
        {
            new[] { "MR", "M+", "M-", "MC" },
            new[] { "()", "xʸ", "√", "π" },
            new[] { "AC", "⌫", "%", "÷" },
            new[] { "7", "8", "9", "×" },
            new[] { "4", "5", "6", "−" },
            new[] { "1", "2", "3", "=" },
            new[] { "0", ".", "+" }
        };

    private static string[][] LandscapeBasicRows(CalculatorRenderState state)
        => new[]
        {
            new[] { state.ScientificModeText, state.AngleModeText, "HIST", "MEMO", "SET", "()", "xʸ", "√", "π" },
            new[] { "MR", "M+", "M-", "MC", "AC", "⌫", "%", "÷" },
            new[] { "7", "8", "9", "1", "2", "3", "=" },
            new[] { "4", "5", "6", "0", ".", "+", "−", "×" }
        };

    private static string[][] LandscapeScientificRows(CalculatorRenderState state)
        => new[]
        {
            new[] { state.ScientificModeText, state.AngleModeText, "HIST", "MEMO", "SET", "MR", "M+", "M-", "MC" },
            new[] { "sin", "cos", "tan", "log", "ln", "x²", "1/x", "!", "2ND" },
            new[] { "7", "8", "9", "⌫", "()", "xʸ", "√", "π" },
            new[] { "4", "5", "6", ".", "−", "÷", "%", "AC" },
            new[] { "1", "2", "3", "0", "+", "×", "ANS", "=" }
        };

    private static SKColor GetButtonFill(string label, SKColor fallback)
        => label switch
        {
            "AC" => ButtonAccent,
            "=" => ButtonEqual,
            "+" or "−" or "×" or "÷" => ButtonOperator,
            "sin" or "cos" or "tan" or "log" or "ln" or "x²" or "1/x" or "!" or "2ND" or "ANS" => ButtonScientific,
            "SCI" or "DEG" or "HIST" or "MEMO" or "SET" => ButtonFunction,
            "MR" or "M+" or "M-" or "MC" or "()" or "xʸ" or "√" or "π" or "⌫" or "%" => ButtonFunction,
            _ => fallback
        };

    private static void DrawText(SKCanvas canvas, string text, float x, float y, float size, SKColor color, SKTextAlign align, bool bold = false)
    {
        using var typeface = SKTypeface.FromFamilyName("monospace", bold ? SKFontStyle.Bold : SKFontStyle.Normal);
        using var font = new SKFont(typeface, Math.Max(1, size));
        using var paint = new SKPaint
        {
            Color = color,
            IsAntialias = true
        };
        canvas.DrawText(text ?? string.Empty, x, y, align, font, paint);
    }

    private static void DrawRoundRect(SKCanvas canvas, SKRect rect, SKColor fill, SKColor stroke, float strokeWidth, float radius)
    {
        using var fillPaint = new SKPaint { Color = fill, IsAntialias = true, Style = SKPaintStyle.Fill };
        using var strokePaint = new SKPaint { Color = stroke, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = strokeWidth };
        canvas.DrawRoundRect(rect, radius, radius, fillPaint);
        canvas.DrawRoundRect(rect, radius, radius, strokePaint);
    }

    private static void DrawShadowRoundRect(SKCanvas canvas, SKRect rect, float radius, float offsetX, float offsetY, float blur)
    {
        using var paint = new SKPaint
        {
            Color = Shadow,
            IsAntialias = true,
            ImageFilter = SKImageFilter.CreateDropShadow(offsetX, offsetY, blur, blur, Shadow)
        };
        canvas.DrawRoundRect(rect, radius, radius, paint);
    }

    private static SKRect Inset(SKRect rect, float inset)
        => new(rect.Left + inset, rect.Top + inset, rect.Right - inset, rect.Bottom - inset);
}
