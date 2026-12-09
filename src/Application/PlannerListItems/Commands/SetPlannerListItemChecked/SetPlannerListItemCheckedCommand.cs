#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;
using ValidationException = Application.Common.Exceptions.ValidationException;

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

    /// <summary>
    /// Gets or sets an optional note recorded when a bucket list item is checked. Only accepted on bucket items.
    /// </summary>
    public string? DoneNote { get; set; }
}

/// <summary>
/// The optional body of a check request.
/// </summary>
public class CheckPlannerListItemBody
{
    /// <summary>
    /// Gets or sets an optional note recorded when a bucket list item is done.
    /// </summary>
    public string? DoneNote { get; set; }
}

/// <summary>
/// Validates <see cref="SetPlannerListItemCheckedCommand"/>.
/// </summary>
public class SetPlannerListItemCheckedCommandValidator : AbstractValidator<SetPlannerListItemCheckedCommand>
{
    /// <summary>
    /// The longest accepted done note.
    /// </summary>
    public const int DoneNoteMaxLength = 1000;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetPlannerListItemCheckedCommandValidator"/> class.
    /// </summary>
    public SetPlannerListItemCheckedCommandValidator()
    {
        RuleFor(x => x.DoneNote)
            .MaximumLength(DoneNoteMaxLength).WithMessage($"DoneNote must not exceed {DoneNoteMaxLength} characters.");

        RuleFor(x => x.DoneNote)
            .Empty().When(x => !x.IsChecked).WithMessage("DoneNote is only accepted when checking an item.");
    }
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

        if (!string.IsNullOrWhiteSpace(request.DoneNote))
        {
            var kind = await _context.PlannerLists
                .Where(l => l.Id == entity.ListId)
                .Select(l => l.Kind)
                .FirstAsync(cancellationToken);
            if (kind != ListKind.Bucket)
            {
                throw new ValidationException(new[]
                {
                    new ValidationFailure(nameof(request.DoneNote), "DoneNote is only accepted on bucket items.")
                });
            }
        }

        if (request.IsChecked)
        {
            entity.Check(_dateTime.UtcNow, request.DoneNote);
        }
        else
        {
            entity.Uncheck();
        }

        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(
            await ListItemDtos.ForItemAsync(_context, entity, cancellationToken),
            request.IsChecked ? "List item checked." : "List item unchecked.");
    }
}
