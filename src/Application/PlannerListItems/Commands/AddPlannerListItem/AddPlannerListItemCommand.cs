#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerListItems.Commands.AddPlannerListItem;

/// <summary>
/// Command to add an unchecked item at the end of one of the caller's lists. On a grocery list, text
/// matching a checked item (trimmed, case-insensitive) reuses that item instead of adding a duplicate.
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

    /// <inheritdoc />
    public string? Aisle { get; set; }

    /// <inheritdoc />
    public bool? IsStaple { get; set; }

    /// <summary>
    /// Gets or sets the FileService identifier of an image the caller uploaded, for wishlist and bucket items;
    /// <c>null</c> means no image.
    /// </summary>
    public long? ImageFileId { get; set; }
}

/// <summary>
/// Handles <see cref="AddPlannerListItemCommand"/>.
/// </summary>
public class AddPlannerListItemCommandHandler : IRequestHandler<AddPlannerListItemCommand, BaseResponse<PlannerListItemDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly ListItemImages _images;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddPlannerListItemCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    /// <param name="images">Attaches item images and deletes image files no longer used.</param>
    public AddPlannerListItemCommandHandler(IApplicationDbContext context, IUser user, ListItemImages images)
    {
        _context = context;
        _user = user;
        _images = images;
    }

    /// <summary>
    /// Adds the item after the list's existing items, or on a grocery list reuses a checked item with
    /// the same text: it is unchecked, moved after the existing items and given any quantity, unit,
    /// aisle or staple flag that was sent.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created or reused item; <see cref="PlannerListItemDto.Reused"/> tells which.</returns>
    public async Task<BaseResponse<PlannerListItemDto>> Handle(AddPlannerListItemCommand request, CancellationToken cancellationToken)
    {
        var list = await _context.GetOwnedListAsync(request.ListId, _user.UserId, cancellationToken);
        ListItemKindFields.EnsureFitsKind(list.Kind, request);

        var maxSort = await _context.PlannerListItems
            .Where(i => i.ListId == list.Id)
            .Select(i => (int?)i.SortOrder)
            .MaxAsync(cancellationToken);

        var nextSort = (maxSort ?? -1) + 1;

        if (list.Kind == ListKind.Grocery)
        {
            var reused = await ReuseCheckedItemAsync(list.Id, request, nextSort, cancellationToken);
            if (reused is not null)
            {
                var dto = await ListItemDtos.ForItemAsync(_context, reused, cancellationToken);
                return BaseResponse<PlannerListItemDto>.Ok(
                    new PlannerListItemDto(reused, dto.ScheduledEvent) { Reused = true },
                    $"Reused item with id {reused.Id}");
            }
        }

        var entity = new PlannerListItem
        {
            ListId = list.Id,
            Text = request.Text!.Trim(),
            Note = ListItemRules.TrimToNull(request.Note),
            Quantity = request.Quantity,
            Unit = ListItemRules.TrimToNull(request.Unit),
            SortOrder = nextSort
        };
        ListItemKindFields.ApplyTo(entity, list.Kind, request);
        await _images.SetAsync(entity, request.ImageFileId, cancellationToken);

        _context.PlannerListItems.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(await ListItemDtos.ForItemAsync(_context, entity, cancellationToken), $"Added item with id {entity.Id}");
    }

    private async Task<PlannerListItem?> ReuseCheckedItemAsync(
        long listId, AddPlannerListItemCommand request, int nextSort, CancellationToken cancellationToken)
    {
        var text = request.Text!.Trim().ToLower();
        var match = await _context.PlannerListItems
            .Where(i => i.ListId == listId && i.IsChecked && i.Text.Trim().ToLower() == text)
            .OrderByDescending(i => i.CheckedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (match is null)
        {
            return null;
        }

        match.Uncheck();
        match.SortOrder = nextSort;
        if (request.Quantity is not null)
        {
            match.Quantity = request.Quantity;
        }

        if (ListItemRules.TrimToNull(request.Unit) is { } unit)
        {
            match.Unit = unit;
        }

        if (ListItemNames.Parse<GroceryAisle>(request.Aisle) is { } aisle)
        {
            match.Aisle = aisle;
        }

        if (request.IsStaple is { } isStaple)
        {
            match.IsStaple = isStaple;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return match;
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
