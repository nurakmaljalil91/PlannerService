#nullable enable
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Common.Security;

/// <summary>
/// Ownership helpers for lists and list items. A list or item owned by another user is reported as not found.
/// </summary>
public static class ListAccess
{
    /// <summary>
    /// Filters lists to those owned by <paramref name="userId"/>. Without a user, nothing matches.
    /// </summary>
    /// <param name="lists">The lists to filter.</param>
    /// <param name="userId">The caller's identifier.</param>
    /// <returns>The caller's own lists.</returns>
    public static IQueryable<PlannerList> OwnedBy(this IQueryable<PlannerList> lists, Guid? userId)
    {
        if (userId is not { } id)
        {
            return lists.Where(l => false);
        }

        return lists.Where(l => l.UserId == id);
    }

    /// <summary>
    /// Loads a list owned by the caller, or throws <see cref="NotFoundException"/>.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="listId">The list identifier.</param>
    /// <param name="userId">The caller's identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The list.</returns>
    public static async Task<PlannerList> GetOwnedListAsync(
        this IApplicationDbContext context,
        long listId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var list = await context.PlannerLists
            .OwnedBy(userId)
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken);

        return list ?? throw new NotFoundException($"List with id {listId} was not found.");
    }

    /// <summary>
    /// Loads an item whose list is owned by the caller, or throws <see cref="NotFoundException"/>.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="itemId">The item identifier.</param>
    /// <param name="userId">The caller's identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The item.</returns>
    public static async Task<PlannerListItem> GetOwnedItemAsync(
        this IApplicationDbContext context,
        long itemId,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        var ownedListIds = context.PlannerLists.OwnedBy(userId).Select(l => l.Id);

        var item = await context.PlannerListItems
            .Where(i => i.Id == itemId && ownedListIds.Contains(i.ListId))
            .FirstOrDefaultAsync(cancellationToken);

        return item ?? throw new NotFoundException($"List item with id {itemId} was not found.");
    }
}
