namespace StockFlow.Application.Features.Import;

public sealed record ImportRowError(int Line, string Field, string Message);

public sealed record ProductImportReport(int TotalRows, int ImportedCount, int FailedCount, IReadOnlyList<ImportRowError> Errors);
