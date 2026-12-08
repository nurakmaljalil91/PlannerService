#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.PlannerLists.Dtos;
using Domain.Common;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerLists.Commands.CreatePlannerList;

/// <summary>
/// Command to create a list owned by the caller.
/// </summary>
public class CreatePlannerListCommand : IRequest<BaseResponse<PlannerListDto>>
{
    /// <summary>
    /// Gets or sets the name of the list.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the kind of the list. Defaults to <c>general</c> when omitted.
    /// </summary>
    public string? Kind { get; set; }

    /// <summary>
    /// Gets or sets the position of the list. Defaults to after the caller's existing lists.
    /// </summary>
    public int? SortOrder { get; set; }
}

/// <summary>
/// Handles <see cref="CreatePlannerListCommand"/>.
/// </summary>
public class CreatePlannerListCommandHandler : IRequestHandler<CreatePlannerListCommand, BaseResponse<PlannerListDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreatePlannerListCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public CreatePlannerListCommandHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Creates the list with the caller as owner.
    /// </summary>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created list.</returns>
    public async Task<BaseResponse<PlannerListDto>> Handle(CreatePlannerListCommand request, CancellationToken cancellationToken)
    {
        var userId = _user.UserId ?? throw new UnauthorizedAccessException();

        ListKindNames.TryParse(request.Kind, out var kind);

        var sortOrder = request.SortOrder ?? await NextSortOrderAsync(userId, cancellationToken);

        var entity = new PlannerList
        {
            UserId = userId,
            Name = request.Name!.Trim(),
            Kind = kind,
            SortOrder = sortOrder
        };

        _context.PlannerLists.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListDto>.Ok(new PlannerListDto(entity, 0, 0), $"Created list with id {entity.Id}");
    }

    private async Task<int> NextSortOrderAsync(Guid userId, CancellationToken cancellationToken)
    {
        var max = await _context.PlannerLists
            .OwnedBy(userId)
            .Select(l => (int?)l.SortOrder)
            .MaxAsync(cancellationToken);

        return (max ?? -1) + 1;
    }
}

/// <summary>
/// Validates <see cref="CreatePlannerListCommand"/>.
/// </summary>
public class CreatePlannerListCommandValidator : AbstractValidator<CreatePlannerListCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreatePlannerListCommandValidator"/> class.
    /// </summary>
    public CreatePlannerListCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters.");

        RuleFor(x => x.Kind)
            .Must(ListKindNames.IsValidOrNull)
            .WithMessage($"Kind must be one of: {string.Join(", ", ListKindNames.All)}.");
    }
}
