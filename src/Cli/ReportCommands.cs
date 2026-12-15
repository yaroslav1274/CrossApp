using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Reports;
using Core.Services;

internal static class ReportCommands
{
    public static int Run(string command, string[] args, string root)
    {
        IOrderStore store = StoreFactory.Create(args, Path.Combine(root, "data", "orders.json"));
        var source = new OrderService(store).All();
        Console.WriteLine($"=== ЛР7 | {store.GetType().Name} | замовлень: {source.Count} ===");
        switch (command)
        {
            case "report-top": PrintTop(source); break;
            case "report-low": 
            case "report-expensive": PrintExpensive(source); break;
            case "report-groups": PrintGroups(source); break;
            case "report-sum": PrintTotals(source); break;
            case "report-top-orders": PrintTopOrders(source); break;
            case "report-deferred": PrintDeferred(source); break;
            case "report-empty": PrintEmpty(); break;
            case "report-all":
                PrintTop(source); PrintExpensive(source); PrintGroups(source);
                PrintTotals(source); PrintTopOrders(source); PrintDeferred(source); PrintEmpty();
                break;
            case "report-extra": PrintExtras(source); break;
            default:
                Console.WriteLine("report-top | report-expensive | report-low | report-groups | report-sum | report-top-orders | report-deferred | report-empty | report-all | report-extra");
                return 1;
        }
        return 0;
    }

    private static void PrintTop(IEnumerable<Order> source)
    {
        Console.WriteLine("\n=== Топ-5 клієнтів за сумою ===");
        Console.WriteLine($"{"Клієнт",-15} {"Замовлень",10} {"Сума",12}");
        foreach (var c in ReportService.TopCustomers(source, 5))
            Console.WriteLine($"{c.CustomerId,-15} {c.Count,10} {c.Total,12:F2}");
    }

    private static void PrintLines(IReadOnlyList<OrderReportLine> rows)
    {
        Console.WriteLine($"{"ID",-24} {"Клієнт",-15} {"Статус",-12} {"Позицій",8} {"Сума",12}");
        foreach (var r in rows)
            Console.WriteLine($"{r.OrderId,-24} {r.CustomerId,-15} {r.Status,-12} {r.LinesCount,8} {r.Total,12:F2}");
        Console.WriteLine($"Рядків: {rows.Count}");
    }

    private static void PrintExpensive(IEnumerable<Order> source)
    {
        Console.WriteLine("\n=== Замовлення дорожче 500 ===");
        PrintLines(ReportService.ExpensiveOrders(source, 500m));
    }

    private static void PrintTopOrders(IEnumerable<Order> source)
    {
        Console.WriteLine("\n=== Топ-5 замовлень за сумою ===");
        PrintLines(ReportService.TopOrders(source, 5));
    }

    private static void PrintGroups(IEnumerable<Order> source)
    {
        Console.WriteLine("\n=== Групування за статусом ===");
        foreach (var g in ReportService.ByStatus(source))
            Console.WriteLine($"{g.Key,-12} замовлень: {g.Count,3}  сума: {g.Total,12:F2}");
    }

    private static void PrintTotals(IEnumerable<Order> source)
    {
        var t = ReportService.Totals(source);
        Console.WriteLine("\n=== Підсумкові агрегати ===");
        Console.WriteLine($"Замовлень: {t.Items}; сума: {t.Total:F2}; середній чек: {t.Average:F2}; максимум: {t.Max:F2}");
    }

    private static void PrintDeferred(IEnumerable<Order> source)
    {
        var d = ReportService.DeferredDemo(source);
        Console.WriteLine("\n=== Відкладене виконання ===");
        Console.WriteLine($"До додавання: {d.Before}; після додавання: {d.After}");
        Console.WriteLine($"Після Clear(): знімок ToList = {d.SnapshotAfterClear}; повторний запит = {d.LiveAfterClear}");
    }

    private static void PrintEmpty()
    {
        var empty = Array.Empty<Order>();
        var t = ReportService.Totals(empty);
        Console.WriteLine("\n=== Порожнє джерело ===");
        Console.WriteLine($"Фільтр: {ReportService.ExpensiveOrders(empty, 500m).Count}; топ: {ReportService.TopCustomers(empty, 5).Count}; групи: {ReportService.ByStatus(empty).Count}");
        Console.WriteLine($"Кількість: {t.Items}; сума: {t.Total:F2}; середнє: {t.Average:F2}; максимум: {t.Max:F2}");
    }

    private static void PrintExtras(IEnumerable<Order> source)
    {
        Console.WriteLine("\n=== Додаткове 1: GroupJoin (клієнти × замовлення) ===");
        foreach (var c in ReportService.ByCustomer(SampleData.Customers(), source))
            Console.WriteLine($"{c.CustomerId,-15} {c.Name,-15} замовлень: {c.Count,3}  сума: {c.Total,12:F2}");
        Console.WriteLine("\n=== Додаткове 2: TopBy у двох звітах ===");
        PrintTop(source); PrintTopOrders(source);
        Console.WriteLine("\n=== Додаткове 3: query syntax ===");
        var query = ReportService.ByStatusQuery(source);
        foreach (var g in query)
            Console.WriteLine($"{g.Key,-12} замовлень: {g.Count,3}  сума: {g.Total,12:F2}");
        Console.WriteLine($"Збіг із method syntax: {query.SequenceEqual(ReportService.ByStatus(source))}");
        Console.WriteLine("\n=== Додаткове 4: Stopwatch (100 000 записів) ===");
        var b = ReportBenchmark.Measure();
        Console.WriteLine($"Вхід: {b.SourceCount}; результат: {b.ResultCount}; повторів: {b.Repetitions}");
        Console.WriteLine($"Без проміжного ToList (медіана): {b.WithoutToListMs:F3} мс");
        Console.WriteLine($"З проміжним ToList (медіана): {b.WithToListMs:F3} мс");
        Console.WriteLine($"Результати однакові: {b.EqualResults}");
    }
}
