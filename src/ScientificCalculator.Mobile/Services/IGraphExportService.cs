using Calculator.Core;

namespace ScientificCalculator.Mobile.Services;

public interface IGraphExportService
{
    Task SharePngAsync(IReadOnlyList<GraphSeries> series, GraphViewport viewport);
}
