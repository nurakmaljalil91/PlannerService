#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Mediator;

namespace Application.PlannerListItems.Commands.SetPlannerListItemChecked;

/// <summary>
/// Command to check or uncheck an item. Checking an already checked item keeps its original checked time;
/// unchecking reuses the same item and clears the time.
/// </summary>
public class SetPlannerListItemCheckedCommand : IRequest<BaseResponse<PlannerListItemDto>>
{
    /// <summary>
    /// Gets or sets the identifier of the item.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item should be checked.
    /// </summary>
    public bool IsChecked { get; set; }
}

/// <summary>
/// Handles <see cref="SetPlannerListItemCheckedCommand"/>.
/// </summary>
public class SetPlannerListItemCheckedCommandHandler : IRequestHandler<SetPlannerListItemCheckedCommand, BaseResponse<PlannerListItemDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly IDateTime _dateTime;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetPlannerListItemCheckedCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    /// <param name="dateTime">The clock used for the checked time.</param>
    public SetPlannerListItemCheckedCommandHandler(IApplicationDbContext context, IUser user, IDateTime dateTime)
    {
        _context = context;
        _user = user;
        _dateTime = dateTime;
    }

    /// <summary>
    /// Checks or unchecks the caller's item.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated item.</returns>
    public async Task<BaseResponse<PlannerListItemDto>> Handle(SetPlannerListItemCheckedCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedItemAsync(request.Id, _user.UserId, cancellationToken);

        if (request.IsChecked)
        {
            entity.Check(_dateTime.UtcNow);
        }
        else
        {
            entity.Uncheck();
        }

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(
            new PlannerListItemDto(entity),
            request.IsChecked ? "List item checked." : "List item unchecked.");
    }
}
