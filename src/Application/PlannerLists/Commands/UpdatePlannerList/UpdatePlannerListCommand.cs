#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerLists.Dtos;
using Domain.Common;
using FluentValidation;
using Mediator;

namespace Application.PlannerLists.Commands.UpdatePlannerList;

/// <summary>
/// Command to rename, change the kind or position of, archive or unarchive a list. Omitted fields are left unchanged.
/// </summary>
public class UpdatePlannerListCommand : IRequest<BaseResponse<PlannerListDto>>
{
    /// <summary>
    /// Gets or sets the identifier of the list to update.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Gets or sets the new name.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the new kind.
    /// </summary>
    public string? Kind { get; set; }

    /// <summary>
    /// Gets or sets the new position.
    /// </summary>
    public int? SortOrder { get; set; }

    /// <summary>
    /// Gets or sets whether the list is archived.
    /// </summary>
    public bool? IsArchived { get; set; }
}

/// <summary>
/// Handles <see cref="UpdatePlannerListCommand"/>.
/// </summary>
public class UpdatePlannerListCommandHandler : IRequestHandler<UpdatePlannerListCommand, BaseResponse<PlannerListDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePlannerListCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public UpdatePlannerListCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Applies the provided changes to the caller's list.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated list.</returns>
    public async Task<BaseResponse<PlannerListDto>> Handle(UpdatePlannerListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.GetOwnedListAsync(request.Id, _user.UserId, cancellationToken);

        if (request.Name is not null)
        {
            entity.Name = request.Name.Trim();
        }

        if (request.Kind is not null && ListKindNames.TryParse(request.Kind, out var kind))
        {
            entity.Kind = kind;
        }

        if (request.SortOrder is { } sortOrder)
        {
            entity.SortOrder = sortOrder;
        }

        if (request.IsArchived is { } isArchived)
        {
            entity.IsArchived = isArchived;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var counts = await ListCounts.ForListsAsync(_context, new[] { entity.Id }, cancellationToken);
        var (open, total) = counts.GetValueOrDefault(entity.Id);
        var totals = await ListCounts.UnboughtTotalsAsync(_context, new[] { entity.Id }, cancellationToken);

        return BaseResponse<PlannerListDto>.Ok(new PlannerListDto(entity, open, total, totals.GetValueOrDefault(entity.Id)), "List updated.");
    }
}

/// <summary>
/// Validates <see cref="UpdatePlannerListCommand"/>.
/// </summary>
public class UpdatePlannerListCommandValidator : AbstractValidator<UpdatePlannerListCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePlannerListCommandValidator"/> class.
    /// </summary>
    public UpdatePlannerListCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name must not be empty.")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters.")
            .When(x => x.Name is not null);

        RuleFor(x => x.Kind)
            .Must(ListKindNames.IsValidOrNull)
            .WithMessage($"Kind must be one of: {string.Join(", ", ListKindNames.All)}.");
    }
}
