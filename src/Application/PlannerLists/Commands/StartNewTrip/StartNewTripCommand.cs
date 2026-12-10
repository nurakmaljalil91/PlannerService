#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerLists.Commands.StartNewTrip;

/// <summary>
/// Command to start a new trip on one of the caller's grocery lists: every checked staple is
/// unchecked so it is on the list again. Other items are left as they are.
/// </summary>
public class StartNewTripCommand : IRequest<BaseResponse<int>>
{
    /// <summary>
    /// Gets or sets the identifier of the grocery list.
    /// </summary>
    public long Id { get; set; }
}

/// <summary>
/// Handles <see cref="StartNewTripCommand"/>.
/// </summary>
public class StartNewTripCommandHandler : IRequestHandler<StartNewTripCommand, BaseResponse<int>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="StartNewTripCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public StartNewTripCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Unchecks the list's checked staples, keeping their sort order.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>How many items were unchecked.</returns>
    public async Task<BaseResponse<int>> Handle(StartNewTripCommand request, CancellationToken cancellationToken)
    {
        var list = await _context.GetOwnedListAsync(request.Id, _user.UserId, cancellationToken);
        GroceryListActions.EnsureGrocery(list, "Start new trip");

        var staples = await _context.PlannerListItems
            .Where(i => i.ListId == list.Id && i.IsChecked && i.IsStaple)
            .ToListAsync(cancellationToken);

        foreach (var staple in staples)
        {
            staple.Uncheck();
        }

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<int>.Ok(staples.Count, $"Started a new trip: {staples.Count} staple(s) back on the list.");
    }
}
