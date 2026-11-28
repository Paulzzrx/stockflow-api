using StockFlow.Application.Features.Reports;

namespace StockFlow.Application.Abstractions.Persistence;

/// <summary>
/// Read-only queries that feed the reports. Aggregation happens in <see cref="ReportService"/>
/// so the business calculations stay provider independent and unit testable.
/// </summary>
public interface IReportQueries
{
    Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockValuationRow>> GetStockValuationRowsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShippedLineRow>> GetShippedLinesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
