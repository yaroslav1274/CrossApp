using Core.Domain;
using Core.Dto;

namespace Core;

public static class SampleData
{
    public static IReadOnlyList<Order> Orders()
    {
        var result = new List<Order>();
        string runId = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        for (int n = 1; n <= 16; n++)
        {
            var order = Order.Create($"SEED-{runId}-{n:000}", $"CLIENT-{(n - 1) % 6 + 1:000}");
            order.AddLine($"PRD-{n:000}", $"Демонстраційний товар {n}", 100m + n * 25m, n % 3 + 1);
            if (n % 4 == 0) order.Confirm();
            else if (n % 5 == 0) order.Cancel();
            result.Add(order);
        }
        return result.AsReadOnly();
    }
    public static IReadOnlyList<CustomerDto> Customers() =>
        Enumerable.Range(1, 7)
            .Select(n => new CustomerDto($"CLIENT-{n:000}", $"Клієнт {n}", $"050000{n:0000}"))
            .ToList().AsReadOnly();
}
