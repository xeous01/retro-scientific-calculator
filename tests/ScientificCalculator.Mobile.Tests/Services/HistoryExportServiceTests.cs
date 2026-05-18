using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using System.Text;

namespace ScientificCalculator.Mobile.Tests.Services;

public sealed class HistoryExportServiceTests : IDisposable
{
    private readonly string tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task ExportCsvAsync_WritesUtf8BomAndPreservesCalculatorSymbols()
    {
        var service = new HistoryExportService(tempDirectory);
        var entries = new[]
        {
            new StandardHistoryEntry("36×36", "1296", Note: "한글 메모"),
            new StandardHistoryEntry("69÷3", "23"),
            new StandardHistoryEntry("5−2", "3"),
            new StandardHistoryEntry("√25+π", "8.14159265359")
        };

        var path = await service.ExportCsvAsync(entries);

        var bytes = await File.ReadAllBytesAsync(path);
        Assert.True(bytes.Take(Encoding.UTF8.GetPreamble().Length).SequenceEqual(Encoding.UTF8.GetPreamble()));

        var csv = await File.ReadAllTextAsync(path, Encoding.UTF8);
        Assert.Contains("\"36×36\"", csv);
        Assert.Contains("\"69÷3\"", csv);
        Assert.Contains("\"5−2\"", csv);
        Assert.Contains("\"√25+π\"", csv);
        Assert.Contains("\"한글 메모\"", csv);
    }

    [Fact]
    public async Task ExportCsvAsync_IncludesMemoryEvents()
    {
        var service = new HistoryExportService(tempDirectory);
        var entries = new[]
        {
            new StandardHistoryEntry("M+ 12", "12", Kind: StandardHistoryEntryKind.Memory),
            new StandardHistoryEntry("MR", "12", Kind: StandardHistoryEntryKind.Memory)
        };

        var path = await service.ExportCsvAsync(entries);

        var csv = await File.ReadAllTextAsync(path, Encoding.UTF8);
        Assert.Contains("\"M+ 12\",\"12\"", csv);
        Assert.Contains("\"MR\",\"12\"", csv);
    }

    [Fact]
    public async Task ExportCsvAsync_FormatsCreatedAtToSeconds()
    {
        var service = new HistoryExportService(tempDirectory);
        var entries = new[]
        {
            new StandardHistoryEntry(
                "1+1",
                "2",
                new DateTimeOffset(2026, 5, 18, 9, 11, 9, 903, TimeSpan.FromHours(9)).AddTicks(6739))
        };

        var path = await service.ExportCsvAsync(entries);

        var csv = await File.ReadAllTextAsync(path, Encoding.UTF8);
        Assert.Contains("\"2026-05-18 09:11:09\"", csv);
        Assert.DoesNotContain(".9036739", csv);
        Assert.DoesNotContain("+09:00", csv);
    }

    [Fact]
    public async Task ExportCsvAsync_EscapesQuotesCommasAndNewlines()
    {
        var service = new HistoryExportService(tempDirectory);
        var entries = new[]
        {
            new StandardHistoryEntry("1, \"quoted\"", "2", Note: "line1\nline2")
        };

        var path = await service.ExportCsvAsync(entries);

        var csv = await File.ReadAllTextAsync(path, Encoding.UTF8);
        Assert.Contains("\"1, \"\"quoted\"\"\"", csv);
        Assert.Contains("\"line1\nline2\"", csv);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDirectory))
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }
}
