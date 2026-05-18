using Calculator.Core;
using System.Text;

namespace ScientificCalculator.Mobile.Services;

public sealed class HistoryExportService : IHistoryExportService
{
    private static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);
    private readonly string? exportDirectory;

    public HistoryExportService(string? exportDirectory = null)
    {
        this.exportDirectory = exportDirectory;
    }

    public async Task<string> ExportCsvAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(GetExportDirectory(), $"calculator-history-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.csv");
        var builder = new StringBuilder();
        builder.AppendLine("Expression,Result,Note,CreatedAt");

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            builder.Append(Escape(entry.Expression));
            builder.Append(',');
            builder.Append(Escape(entry.Result));
            builder.Append(',');
            builder.Append(Escape(entry.Note ?? string.Empty));
            builder.Append(',');
            builder.AppendLine(Escape(FormatCreatedAt(entry.CreatedAt)));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        await File.WriteAllTextAsync(path, builder.ToString(), Utf8WithBom, cancellationToken);
        return path;
    }

    private string GetExportDirectory()
    {
        if (!string.IsNullOrWhiteSpace(exportDirectory))
        {
            return exportDirectory;
        }

#if ANDROID || IOS || MACCATALYST || WINDOWS || TIZEN
        return FileSystem.CacheDirectory;
#else
        return Path.GetTempPath();
#endif
    }

    private static string Escape(string value)
    {
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private static string FormatCreatedAt(DateTimeOffset createdAt)
    {
        return createdAt == default
            ? string.Empty
            : createdAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    }
}
