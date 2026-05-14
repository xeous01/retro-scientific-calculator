using Calculator.Core;
using System.Text;

namespace ScientificCalculator.Mobile.Services;

public interface IHistoryExportService
{
    Task<string> ExportCsvAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default);
}

public sealed class HistoryExportService : IHistoryExportService
{
    public async Task<string> ExportCsvAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"calculator-history-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.csv");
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
            builder.AppendLine(Escape(entry.CreatedAt.ToString("O")));
        }

        await File.WriteAllTextAsync(path, builder.ToString(), cancellationToken);
        return path;
    }

    private static string Escape(string value)
    {
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
