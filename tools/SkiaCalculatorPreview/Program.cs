using ScientificCalculator.Mobile.Rendering;

var options = ParseArgs(args);

var width = GetRequiredDouble(options, "width");
var height = GetRequiredDouble(options, "height");
var output = GetRequired(options, "output");
var mode = GetOptional(options, "mode", "basic");
var orientation = GetOptional(options, "orientation", "portrait");
var display = GetOptional(options, "display", "1234567890");
var expression = GetOptional(options, "expression", "1234567890");
var mini1 = GetOptional(options, "mini1", "");
var mini2 = GetOptional(options, "mini2", "");
var mini3 = GetOptional(options, "mini3", "");
var targetWidth = GetOptionalDouble(options, "target-width", width);
var targetHeight = GetOptionalDouble(options, "target-height", height);

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);

var state = CalculatorRenderState.Create(width, height, mode, orientation, display, expression, mini1, mini2, mini3);
var renderer = new CalculatorSkiaRenderer();
var sourceWidth = (int)Math.Round(width);
var sourceHeight = (int)Math.Round(height);
var outputWidth = (int)Math.Round(targetWidth);
var outputHeight = (int)Math.Round(targetHeight);
if (sourceWidth == outputWidth && sourceHeight == outputHeight)
{
    renderer.SavePng(state, output, sourceWidth, sourceHeight);
}
else
{
    using var source = renderer.RenderBitmap(state, sourceWidth, sourceHeight);
    using var resized = new SkiaSharp.SKBitmap(outputWidth, outputHeight, SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Premul);
    using var canvas = new SkiaSharp.SKCanvas(resized);
    canvas.Clear(SkiaSharp.SKColors.Transparent);
    using var paint = new SkiaSharp.SKPaint
    {
        IsAntialias = true,
        FilterQuality = SkiaSharp.SKFilterQuality.High
    };
    canvas.DrawBitmap(source, new SkiaSharp.SKRect(0, 0, outputWidth, outputHeight), paint);
    using var image = SkiaSharp.SKImage.FromBitmap(resized);
    using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
    using var stream = File.Open(output, FileMode.Create, FileAccess.Write, FileShare.None);
    data.SaveTo(stream);
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        var key = args[i];
        if (!key.StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var name = key[2..];
        var value = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal)
            ? args[++i]
            : "true";
        result[name] = value;
    }

    return result;
}

static string GetRequired(Dictionary<string, string> options, string key)
{
    if (!options.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
    {
        throw new ArgumentException($"Missing required --{key}.");
    }

    return value;
}

static string GetOptional(Dictionary<string, string> options, string key, string fallback)
    => options.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

static double GetRequiredDouble(Dictionary<string, string> options, string key)
{
    var value = GetRequired(options, key);
    return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : throw new ArgumentException($"Invalid --{key}: {value}");
}

static double GetOptionalDouble(Dictionary<string, string> options, string key, double fallback)
{
    if (!options.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
    {
        return fallback;
    }

    return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : throw new ArgumentException($"Invalid --{key}: {value}");
}
