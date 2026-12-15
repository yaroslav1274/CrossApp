using Core.Domain;
using Core.Dto;

namespace Core.Reports;

public static class ReportService
{
    private static OrderReportLine ToLine(Order o) =>
        new(o.Id, o.CustomerId, o.Status.ToString(), o.Lines.Count, o.Total);

    public static IReadOnlyList<OrderReportLine> ExpensiveOrders(IEnumerable<Order> source, decimal threshold) =>
        source.Where(o => o.Total > threshold)
              .OrderByDescending(o => o.Total).ThenBy(o => o.Id, StringComparer.Ordinal)
              .Select(ToLine).ToList().AsReadOnly();

    public static IReadOnlyList<CustomerSummary> TopCustomers(IEnumerable<Order> source, int n) =>
        source.GroupBy(o => o.CustomerId, StringComparer.Ordinal)
              .Select(g => new CustomerSummary(g.Key, g.Count(), g.Sum(o => o.Total)))
              .TopBy(c => c.Total, c => c.CustomerId, n).ToList().AsReadOnly();

    public static IReadOnlyList<GroupSummary> ByStatus(IEnumerable<Order> source) =>
        source.GroupBy(o => o.Status)
              .OrderByDescending(g => g.Sum(o => o.Total)).ThenBy(g => g.Key)
              .Select(g => new GroupSummary(g.Key.ToString(), g.Count(), g.Sum(o => o.Total)))
              .ToList().AsReadOnly();

    public static TotalsSummary Totals(IEnumerable<Order> source)
    {
        var list = source.Select(o => o.Total).ToList();
        return list.Count == 0 ? new(0, 0m, 0m, 0m)
            : new(list.Count, list.Sum(), list.Average(), list.Max());
    }

    public static IReadOnlyList<OrderReportLine> TopOrders(IEnumerable<Order> source, int n) =>
        source.TopBy(o => o.Total, o => o.Id, n).Select(ToLine).ToList().AsReadOnly();

    public static IReadOnlyList<CustomerOrderSummary> ByCustomer(IEnumerable<CustomerDto> customers,
        IEnumerable<Order> orders) =>
        customers.GroupJoin(orders, c => c.Id, o => o.CustomerId,
            (c, group) => new CustomerOrderSummary(c.Id, c.Name, group.Count(), group.Sum(o => o.Total)),
            StringComparer.Ordinal)
            .OrderBy(c => c.CustomerId, StringComparer.Ordinal).ToList().AsReadOnly();

    public static IReadOnlyList<GroupSummary> ByStatusQuery(IEnumerable<Order> source)
    {
        var query = from order in source
                    group order by order.Status into g
                    let total = g.Sum(o => o.Total)
                    orderby total descending, g.Key
                    select new GroupSummary(g.Key.ToString(), g.Count(), total);
        return query.ToList().AsReadOnly();
    }

    public static DeferredResult DeferredDemo(IEnumerable<Order> orders, decimal threshold = 500m)
    {
        var source = orders.ToList();
        var query = source.Where(o => o.Total > threshold).Select(ToLine);
        int before = query.Count();
        var added = Order.Create("DEFERRED-" + Guid.NewGuid().ToString("N"), "CLIENT-DEMO");
        added.AddLine("P-DEMO", "Тестова позиція", Math.Max(0m, threshold) + 1m, 1);
        source.Add(added);
        int after = query.Count();
        var snapshot = query.ToList();
        source.Clear();
        return new(before, after, snapshot.Count, query.Count());
    }
}
