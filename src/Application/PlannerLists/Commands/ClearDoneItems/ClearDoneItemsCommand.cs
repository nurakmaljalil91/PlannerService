#nullable enable
using Application.Common.Interfaces;
using Application.PlannerListItems;
using Application.Common.Security;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerLists.Commands.ClearDoneItems;

/// <summary>
/// Command to clear done items on one of the caller's grocery lists: every checked item that is not
/// a staple is deleted. Staples and unchecked items are kept.
/// </summary>
public class ClearDoneItemsCommand : IRequest<BaseResponse<int>>
{
    /// <summary>
    /// Gets or sets the identifier of the grocery list.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="ClearDoneItemsCommand"/>.
/// </summary>
public class ClearDoneItemsCommandHandler : IRequestHandler<ClearDoneItemsCommand, BaseResponse<int>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly ListItemImages _images;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClearDoneItemsCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    /// <param name="images">Attaches item images and deletes image files no longer used.</param>
    public ClearDoneItemsCommandHandler(IApplicationDbContext context, IUser user, ListItemImages images)
    {
        _context = context;
        _user = user;
        _images = images;
    }

    /// <summary>
    /// Deletes the list's checked items that are not staples.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>How many items were deleted.</returns>
    public async Task<BaseResponse<int>> Handle(ClearDoneItemsCommand request, CancellationToken cancellationToken)
    {
        var list = await _context.GetOwnedListAsync(request.Id, _user.UserId, cancellationToken);
        GroceryListActions.EnsureGrocery(list, "Clear done");

        var done = await _context.PlannerListItems
            .Where(i => i.ListId == list.Id && i.IsChecked && !i.IsStaple)
            .ToListAsync(cancellationToken);

        _context.PlannerListItems.RemoveRange(done);
        await _context.SaveChangesAsync(cancellationToken);
        await _images.DeleteUnusedAsync(done.Select(i => i.ImageFileId));

        return BaseResponse<int>.Ok(done.Count, $"Cleared {done.Count} done item(s).");
    }
}
