#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using FluentValidation;
using Mediator;

namespace Application.PlannerListItems.Commands.UpdatePlannerListItem;

/// <summary>
/// Command to replace an item's text, note, quantity and unit, and optionally move it. Its checked state is not changed.
/// </summary>
public class UpdatePlannerListItemCommand : IRequest<BaseResponse<PlannerListItemDto>>
{
    /// <summary>
    /// Gets or sets the identifier of the item.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Gets or sets the item text.
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// Gets or sets the note; <c>null</c> clears it.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Gets or sets the quantity; <c>null</c> clears it.
    /// </summary>
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Gets or sets the unit; <c>null</c> clears it.
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>
    /// Gets or sets a new position; <c>null</c> keeps the current one.
    /// </summary>
    public int? SortOrder { get; set; }
}

/// <summary>
/// Handles <see cref="UpdatePlannerListItemCommand"/>.
/// </summary>
public class UpdatePlannerListItemCommandHandler : IRequestHandler<UpdatePlannerListItemCommand, BaseResponse<PlannerListItemDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePlannerListItemCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public UpdatePlannerListItemCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Updates the caller's item.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated item.</returns>
    public async Task<BaseResponse<PlannerListItemDto>> Handle(UpdatePlannerListItemCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedItemAsync(request.Id, _user.UserId, cancellationToken);

        entity.Text = request.Text!.Trim();
        entity.Note = ListItemRules.TrimToNull(request.Note);
        entity.Quantity = request.Quantity;
        entity.Unit = ListItemRules.TrimToNull(request.Unit);

        if (request.SortOrder is { } sortOrder)
        {
            entity.SortOrder = sortOrder;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(new PlannerListItemDto(entity), "List item updated.");
    }
}

/// <summary>
/// Validates <see cref="UpdatePlannerListItemCommand"/>.
/// </summary>
public class UpdatePlannerListItemCommandValidator : AbstractValidator<UpdatePlannerListItemCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePlannerListItemCommandValidator"/> class.
    /// </summary>
    public UpdatePlannerListItemCommandValidator()
    {
        this.ApplyItemFieldRules(x => x.Text, x => x.Note, x => x.Quantity, x => x.Unit);
    }
}
