using System.Diagnostics;
using Core.Domain;

namespace Core.Reports;

public static class ReportBenchmark
{
    private static List<OrderReportLine> Run(IEnumerable<Order> source, bool materialize)
    {
        IEnumerable<Order> filtered = source.Where(o => o.Total > 500m);
        if (materialize) filtered = filtered.ToList();
        return filtered.OrderByDescending(o => o.Total).ThenBy(o => o.Id, StringComparer.Ordinal)
            .Select(o => new OrderReportLine(o.Id, o.CustomerId, o.Status.ToString(), o.Lines.Count, o.Total))
            .ToList();
    }

    public static BenchmarkResult Measure(int size = 100_000, int repetitions = 5)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(repetitions);
        var source = new List<Order>(size);
        for (int i = 0; i < size; i++)
        {
            var o = Order.Create($"BENCH-{i:D6}", $"CLIENT-{i % 100:D3}");
            o.AddLine("P-BENCH", "Тестовий товар", 100m + i % 1000, 1);
            source.Add(o);
        }
        var expected = Run(source, false);
        var comparison = Run(source, true);
        bool equal = expected.SequenceEqual(comparison);
        var without = new List<double>(repetitions);
        var with = new List<double>(repetitions);
        double Time(bool materialize)
        {
            var sw = Stopwatch.StartNew();
            var result = Run(source, materialize);
            sw.Stop();
            equal &= expected.SequenceEqual(result);
            return sw.Elapsed.TotalMilliseconds;
        }
        for (int i = 0; i < repetitions; i++)
        {
            if (i % 2 == 0) { without.Add(Time(false)); with.Add(Time(true)); }
            else { with.Add(Time(true)); without.Add(Time(false)); }
        }
        static double Median(List<double> values)
        {
            values.Sort();
            int mid = values.Count / 2;
            return values.Count % 2 == 0 ? (values[mid - 1] + values[mid]) / 2 : values[mid];
        }
        return new(size, expected.Count, Median(without), Median(with), equal, repetitions);
    }
}
