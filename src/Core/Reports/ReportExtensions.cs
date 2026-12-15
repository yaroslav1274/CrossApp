namespace Core.Reports;

public static class ReportExtensions
{
    public static IEnumerable<T> TopBy<T, TKey>(this IEnumerable<T> source,
        Func<T, TKey> selector, Func<T, string> tieBreaker, int n)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(tieBreaker);
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        return source.OrderByDescending(selector)
                     .ThenBy(tieBreaker, StringComparer.Ordinal).Take(n);
    }
}
