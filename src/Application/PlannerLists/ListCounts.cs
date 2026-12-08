#nullable enable
using Application.Common.Interfaces;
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
}
