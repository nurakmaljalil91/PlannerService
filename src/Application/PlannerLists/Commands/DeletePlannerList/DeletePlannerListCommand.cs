#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Domain.Common;
using Mediator;

namespace Application.PlannerLists.Commands.DeletePlannerList;

/// <summary>
/// Command to delete a list and all its items.
/// </summary>
public class DeletePlannerListCommand : IRequest<BaseResponse<string>>
{
    /// <summary>
    /// Gets or sets the identifier of the list to delete.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="DeletePlannerListCommand"/>.
/// </summary>
public class DeletePlannerListCommandHandler : IRequestHandler<DeletePlannerListCommand, BaseResponse<string>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeletePlannerListCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public DeletePlannerListCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Deletes the caller's list together with its items.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A confirmation message.</returns>
    public async Task<BaseResponse<string>> Handle(DeletePlannerListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedListAsync(request.Id, _user.UserId, cancellationToken);

        var items = _context.PlannerListItems.Where(i => i.ListId == entity.Id);
        _context.PlannerListItems.RemoveRange(items);
        _context.PlannerLists.Remove(entity);

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<string>.Ok($"List with id {request.Id} deleted successfully.");
    }
}
