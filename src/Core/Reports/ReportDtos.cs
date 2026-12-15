namespace Core.Reports;

public sealed record OrderReportLine(string OrderId, string CustomerId, string Status,
                                     int LinesCount, decimal Total);
public sealed record GroupSummary(string Key, int Count, decimal Total);
public sealed record CustomerSummary(string CustomerId, int Count, decimal Total);
public sealed record TotalsSummary(int Items, decimal Total, decimal Average, decimal Max);
public sealed record CustomerOrderSummary(string CustomerId, string Name, int Count, decimal Total);
public sealed record DeferredResult(int Before, int After, int SnapshotAfterClear, int LiveAfterClear);
public sealed record BenchmarkResult(int SourceCount, int ResultCount, double WithoutToListMs,
                                     double WithToListMs, bool EqualResults, int Repetitions);
