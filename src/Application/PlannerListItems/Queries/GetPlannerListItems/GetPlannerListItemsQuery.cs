#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerListItems.Queries.GetPlannerListItems;

/// <summary>
/// Query for the items of one of the caller's lists: unchecked items in sort order,
/// then checked items with the most recently checked first.
/// </summary>
public class GetPlannerListItemsQuery : IRequest<BaseResponse<IReadOnlyList<PlannerListItemDto>>>
{
    /// <summary>
    /// Gets or sets the identifier of the list.
    /// </summary>
    public long ListId { get; set; }
}

/// <summary>
/// Handles <see cref="GetPlannerListItemsQuery"/>.
/// </summary>
public class GetPlannerListItemsQueryHandler : IRequestHandler<GetPlannerListItemsQuery, BaseResponse<IReadOnlyList<PlannerListItemDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPlannerListItemsQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public GetPlannerListItemsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Returns the list's items in display order.
    /// </summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The ordered items.</returns>
    public async Task<BaseResponse<IReadOnlyList<PlannerListItemDto>>> Handle(GetPlannerListItemsQuery request, CancellationToken cancellationToken)
    {
        var list = await _context.GetOwnedListAsync(request.ListId, _user.UserId, cancellationToken);

        var items = await _context.PlannerListItems
            .AsNoTracking()
            .Where(i => i.ListId == list.Id)
            .ToListAsync(cancellationToken);

        IReadOnlyList<PlannerListItemDto> ordered = items
            .Where(i => !i.IsChecked)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id)
            .Concat(items
                .Where(i => i.IsChecked)
                .OrderByDescending(i => i.CheckedAt)
                .ThenBy(i => i.Id))
            .Select(i => new PlannerListItemDto(i))
            .ToList();

        return BaseResponse<IReadOnlyList<PlannerListItemDto>>.Ok(ordered);
    }
}
