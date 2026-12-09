#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerListItems.Commands.AddPlannerListItem;

/// <summary>
/// Command to add an unchecked item at the end of one of the caller's lists.
/// </summary>
public class AddPlannerListItemCommand : IRequest<BaseResponse<PlannerListItemDto>>, IListItemKindFields
{
    /// <summary>
    /// Gets or sets the identifier of the list.
    /// </summary>
    public long ListId { get; set; }

    /// <summary>
    /// Gets or sets the item text.
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// Gets or sets an optional note.
    /// </summary>
    public string? Note { get; set; }

    /// <summary>
    /// Gets or sets an optional quantity (greater than zero).
    /// </summary>
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Gets or sets an optional unit for the quantity.
    /// </summary>
    public string? Unit { get; set; }

    /// <inheritdoc />
    public decimal? Price { get; set; }

    /// <inheritdoc />
    public string? Currency { get; set; }

    /// <inheritdoc />
    public string? Url { get; set; }

    /// <inheritdoc />
    public string? Priority { get; set; }

    /// <inheritdoc />
    public string? Category { get; set; }

    /// <inheritdoc />
    public DateOnly? TargetDate { get; set; }
}

/// <summary>
/// Handles <see cref="AddPlannerListItemCommand"/>.
/// </summary>
public class AddPlannerListItemCommandHandler : IRequestHandler<AddPlannerListItemCommand, BaseResponse<PlannerListItemDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddPlannerListItemCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public AddPlannerListItemCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Adds the item after the list's existing items.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created item.</returns>
    public async Task<BaseResponse<PlannerListItemDto>> Handle(AddPlannerListItemCommand request, CancellationToken cancellationToken)
    {
        var list = await _context.GetOwnedListAsync(request.ListId, _user.UserId, cancellationToken);
        ListItemKindFields.EnsureFitsKind(list.Kind, request);

        var maxSort = await _context.PlannerListItems
            .Where(i => i.ListId == list.Id)
            .Select(i => (int?)i.SortOrder)
            .MaxAsync(cancellationToken);

        var entity = new PlannerListItem
        {
            ListId = list.Id,
            Text = request.Text!.Trim(),
            Note = ListItemRules.TrimToNull(request.Note),
            Quantity = request.Quantity,
            Unit = ListItemRules.TrimToNull(request.Unit),
            SortOrder = (maxSort ?? -1) + 1
        };
        ListItemKindFields.ApplyTo(entity, list.Kind, request);

        _context.PlannerListItems.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(await ListItemDtos.ForItemAsync(_context, entity, cancellationToken), $"Added item with id {entity.Id}");
    }
}

/// <summary>
/// Validates <see cref="AddPlannerListItemCommand"/>.
/// </summary>
public class AddPlannerListItemCommandValidator : AbstractValidator<AddPlannerListItemCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddPlannerListItemCommandValidator"/> class.
    /// </summary>
    public AddPlannerListItemCommandValidator()
    {
        this.ApplyItemFieldRules(x => x.Text, x => x.Note, x => x.Quantity, x => x.Unit);
        Include(new ListItemKindFieldsValidator<AddPlannerListItemCommand>());
    }
}
