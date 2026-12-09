#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerLists.Dtos;
using Domain.Common;
using Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerLists.Queries.GetPlannerLists;

/// <summary>
/// Query for the caller's lists, ordered by sort order then name, with item counts.
/// </summary>
public class GetPlannerListsQuery : IRequest<BaseResponse<IReadOnlyList<PlannerListDto>>>
{
    /// <summary>
    /// Gets or sets a value indicating whether archived lists are included.
    /// </summary>
    public bool IncludeArchived { get; set; }
}

/// <summary>
/// Handles <see cref="GetPlannerListsQuery"/>.
/// </summary>
public class GetPlannerListsQueryHandler : IRequestHandler<GetPlannerListsQuery, BaseResponse<IReadOnlyList<PlannerListDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPlannerListsQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public GetPlannerListsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Returns the caller's lists.
    /// </summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The lists with their counts.</returns>
    public async Task<BaseResponse<IReadOnlyList<PlannerListDto>>> Handle(GetPlannerListsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.PlannerLists.AsNoTracking().OwnedBy(_user.UserId);

        if (!request.IncludeArchived)
        {
            query = query.Where(l => !l.IsArchived);
        }

        var lists = await query
            .OrderBy(l => l.SortOrder)
            .ThenBy(l => l.Name)
            .ToListAsync(cancellationToken);

        var counts = await ListCounts.ForListsAsync(_context, lists.Select(l => l.Id).ToList(), cancellationToken);
        var totals = await ListCounts.UnboughtTotalsAsync(
            _context,
            lists.Where(l => l.Kind == ListKind.Wishlist).Select(l => l.Id).ToList(),
            cancellationToken);

        IReadOnlyList<PlannerListDto> result = lists
            .Select(l =>
            {
                var (open, total) = counts.GetValueOrDefault(l.Id);
                return new PlannerListDto(l, open, total, totals.GetValueOrDefault(l.Id));
            })
            .ToList();

        return BaseResponse<IReadOnlyList<PlannerListDto>>.Ok(result);
    }
}
