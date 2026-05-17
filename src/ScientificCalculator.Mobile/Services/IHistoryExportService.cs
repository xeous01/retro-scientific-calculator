using Calculator.Core;

namespace ScientificCalculator.Mobile.Services;

public interface IHistoryExportService
{
    Task<string> ExportCsvAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default);
}
