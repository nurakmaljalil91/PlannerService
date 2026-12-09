#nullable enable
using Application.Common.Interfaces;
using Application.PlannerLists.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerLists;

/// <summary>
/// Computes open and total item counts for lists in one grouped query.
/// </summary>
public static class ListCounts
{
    /// <summary>
    /// Returns the open and total item counts per list identifier. Lists without items are absent.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="listIds">The list identifiers.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Counts keyed by list identifier.</returns>
    public static async Task<Dictionary<long, (int Open, int Total)>> ForListsAsync(
        IApplicationDbContext context,
        IReadOnlyCollection<long> listIds,
        CancellationToken cancellationToken)
    {
        if (listIds.Count == 0)
        {
            return new Dictionary<long, (int Open, int Total)>();
        }

        var rows = await context.PlannerListItems
            .Where(i => listIds.Contains(i.ListId))
            .GroupBy(i => i.ListId)
            .Select(g => new { ListId = g.Key, Open = g.Count(i => !i.IsChecked), Total = g.Count() })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.ListId, r => (r.Open, r.Total));
    }

    /// <summary>
    /// Sums the prices of the unchecked, priced items of the given lists per currency.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="listIds">The list identifiers; pass only wishlists.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The totals per list, ordered by currency. Lists with nothing to buy are absent.</returns>
    public static async Task<Dictionary<long, IReadOnlyList<CurrencyAmountDto>>> UnboughtTotalsAsync(
        IApplicationDbContext context,
        IReadOnlyCollection<long> listIds,
        CancellationToken cancellationToken)
    {
        if (listIds.Count == 0)
        {
            return new Dictionary<long, IReadOnlyList<CurrencyAmountDto>>();
        }

        var rows = await context.PlannerListItems
            .Where(i => listIds.Contains(i.ListId) && !i.IsChecked && i.Price != null && i.Currency != null)
            .GroupBy(i => new { i.ListId, i.Currency })
            .Select(g => new { g.Key.ListId, g.Key.Currency, Amount = g.Sum(i => i.Price!.Value) })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.ListId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CurrencyAmountDto>)g
                    .OrderBy(r => r.Currency, StringComparer.Ordinal)
                    .Select(r => new CurrencyAmountDto(r.Currency!, r.Amount))
                    .ToList());
    }
}
