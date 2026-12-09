#nullable enable
using Application.Common.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerListItems.Dtos;

/// <summary>
/// Builds item DTOs, joining the Planner event each scheduled item links to so the shown time
/// always matches the event and a deleted event reads as not scheduled.
/// </summary>
public static class ListItemDtos
{
    /// <summary>
    /// Builds the DTO of one item.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="item">The item.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The DTO.</returns>
    public static async Task<PlannerListItemDto> ForItemAsync(
        IApplicationDbContext context,
        PlannerListItem item,
        CancellationToken cancellationToken)
        => (await ForItemsAsync(context, new[] { item }, cancellationToken))[0];

    /// <summary>
    /// Builds the DTOs of several items, keeping their order.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">The items.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The DTOs in the same order.</returns>
    public static async Task<IReadOnlyList<PlannerListItemDto>> ForItemsAsync(
        IApplicationDbContext context,
        IReadOnlyList<PlannerListItem> items,
        CancellationToken cancellationToken)
    {
        var eventIds = items.Where(i => i.EventId is not null).Select(i => i.EventId!.Value).Distinct().ToList();
        var events = eventIds.Count == 0
            ? new Dictionary<long, ScheduledEventDto>()
            : await context.Events
                .AsNoTracking()
                .Where(e => eventIds.Contains(e.Id))
                .Select(e => new ScheduledEventDto(e.Id, e.StartTime, e.IsAllDay))
                .ToDictionaryAsync(e => e.Id, cancellationToken);

        return items
            .Select(i => new PlannerListItemDto(
                i,
                i.EventId is { } id ? events.GetValueOrDefault(id) : null))
            .ToList();
    }
}

/// <summary>
/// The Planner event a bucket list item is scheduled as.
/// </summary>
/// <param name="Id">The event identifier.</param>
/// <param name="StartTime">The event's start time.</param>
/// <param name="IsAllDay">Whether the event lasts all day.</param>
public record ScheduledEventDto(long Id, DateTime StartTime, bool IsAllDay);
