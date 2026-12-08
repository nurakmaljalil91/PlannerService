#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Domain.Common;
using Mediator;

namespace Application.PlannerListItems.Commands.DeletePlannerListItem;

/// <summary>
/// Command to delete an item from one of the caller's lists.
/// </summary>
public class DeletePlannerListItemCommand : IRequest<BaseResponse<string>>
{
    /// <summary>
    /// Gets or sets the identifier of the item.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="DeletePlannerListItemCommand"/>.
/// </summary>
public class DeletePlannerListItemCommandHandler : IRequestHandler<DeletePlannerListItemCommand, BaseResponse<string>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeletePlannerListItemCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public DeletePlannerListItemCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Deletes the caller's item.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A confirmation message.</returns>
    public async Task<BaseResponse<string>> Handle(DeletePlannerListItemCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedItemAsync(request.Id, _user.UserId, cancellationToken);

        _context.PlannerListItems.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<string>.Ok($"List item with id {request.Id} deleted successfully.");
    }
}
