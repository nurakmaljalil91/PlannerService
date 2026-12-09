#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerLists.Dtos;
using Domain.Common;
using Domain.Enums;
using Mediator;

namespace Application.PlannerLists.Queries.GetPlannerListById;

/// <summary>
/// Query for one of the caller's lists with its item counts.
/// </summary>
public class GetPlannerListByIdQuery : IRequest<BaseResponse<PlannerListDto>>
{
    /// <summary>
    /// Gets or sets the identifier of the list.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="GetPlannerListByIdQuery"/>.
/// </summary>
public class GetPlannerListByIdQueryHandler : IRequestHandler<GetPlannerListByIdQuery, BaseResponse<PlannerListDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPlannerListByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public GetPlannerListByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Returns the list, or throws not found when it is missing or owned by another user.
    /// </summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The list.</returns>
    public async Task<BaseResponse<PlannerListDto>> Handle(GetPlannerListByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedListAsync(request.Id, _user.UserId, cancellationToken);
        var counts = await ListCounts.ForListsAsync(_context, new[] { entity.Id }, cancellationToken);
        var (open, total) = counts.GetValueOrDefault(entity.Id);
        var totals = entity.Kind == ListKind.Wishlist
            ? await ListCounts.UnboughtTotalsAsync(_context, new[] { entity.Id }, cancellationToken)
            : new Dictionary<long, IReadOnlyList<CurrencyAmountDto>>();

        return BaseResponse<PlannerListDto>.Ok(new PlannerListDto(entity, open, total, totals.GetValueOrDefault(entity.Id)));
    }
}
