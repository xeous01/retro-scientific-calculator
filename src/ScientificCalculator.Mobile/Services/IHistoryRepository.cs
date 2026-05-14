using Calculator.Core;

namespace ScientificCalculator.Mobile.Services;

public interface IHistoryRepository
{
    Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
