#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Mediator;

namespace Application.PlannerListItems.Queries.GetPlannerListItemById;

/// <summary>
/// Query for one item in one of the caller's lists.
/// </summary>
public class GetPlannerListItemByIdQuery : IRequest<BaseResponse<PlannerListItemDto>>
{
    /// <summary>
    /// Gets or sets the identifier of the item.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="GetPlannerListItemByIdQuery"/>.
/// </summary>
public class GetPlannerListItemByIdQueryHandler : IRequestHandler<GetPlannerListItemByIdQuery, BaseResponse<PlannerListItemDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPlannerListItemByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public GetPlannerListItemByIdQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Returns the item, or throws not found when it is missing or in another user's list.
    /// </summary>
    /// <param name="request">The query.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The item.</returns>
    public async Task<BaseResponse<PlannerListItemDto>> Handle(GetPlannerListItemByIdQuery request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedItemAsync(request.Id, _user.UserId, cancellationToken);
        return BaseResponse<PlannerListItemDto>.Ok(await ListItemDtos.ForItemAsync(_context, entity, cancellationToken));
    }
}
