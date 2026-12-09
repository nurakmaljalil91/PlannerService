#nullable enable
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.Events.Commands.CreateEvent;
using Application.PlannerListItems.Dtos;
using Domain.Common;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;
using ValidationException = Application.Common.Exceptions.ValidationException;

namespace Application.PlannerListItems.Commands.ScheduleListItem;

/// <summary>
/// Schedules an open bucket list item as a new Planner event and links the item to it.
/// </summary>
public class ScheduleListItemCommand : IRequest<BaseResponse<PlannerListItemDto>>
{
    /// <summary>
    /// Gets or sets the item identifier.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Gets or sets the calendar to create the event in. The user must own it.
    /// </summary>
    public long CalendarId { get; set; }

    /// <summary>
    /// Gets or sets the event start time.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the event end time.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the event lasts all day.
    /// </summary>
    public bool IsAllDay { get; set; }
}

/// <summary>
/// Handles <see cref="ScheduleListItemCommand"/> by sending a <see cref="CreateEventCommand"/>, so the
/// usual calendar ownership rules apply, then linking the item to the new event.
/// </summary>
public class ScheduleListItemCommandHandler : IRequestHandler<ScheduleListItemCommand, BaseResponse<PlannerListItemDto>>
{
    /// <summary>
    /// The longest event title; longer item text is shortened.
    /// </summary>
    public const int TitleMaxLength = 200;

    /// <summary>
    /// The longest event description; a longer item note is shortened.
    /// </summary>
    public const int DescriptionMaxLength = 1000;

    private readonly IApplicationDbContext _context;
    private readonly IUser _user;
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduleListItemCommandHandler"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="user">The current user.</param>
    /// <param name="mediator">The mediator used to create the event.</param>
    public ScheduleListItemCommandHandler(IApplicationDbContext context, IUser user, IMediator mediator)
    {
        _context = context;
        _user = user;
        _mediator = mediator;
    }

    /// <inheritdoc />
    public async Task<BaseResponse<PlannerListItemDto>> Handle(ScheduleListItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _context.GetOwnedItemAsync(request.Id, _user.UserId, cancellationToken);
        var kind = await _context.PlannerLists
            .Where(l => l.Id == item.ListId)
            .Select(l => l.Kind)
            .FirstAsync(cancellationToken);

        if (kind != ListKind.Bucket)
        {
            throw Invalid("Only bucket list items can be scheduled.");
        }

        if (item.IsChecked)
        {
            throw Invalid("A done bucket list item cannot be scheduled.");
        }

        var created = await _mediator.Send(
            new CreateEventCommand
            {
                Title = Shorten(item.Text, TitleMaxLength),
                Description = item.Note is null ? null : Shorten(item.Note, DescriptionMaxLength),
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                IsAllDay = request.IsAllDay,
                CalendarId = request.CalendarId
            },
            cancellationToken);

        item.EventId = created.Data!.Id;
        await _context.SaveChangesAsync(cancellationToken);

        return BaseResponse<PlannerListItemDto>.Ok(
            new PlannerListItemDto(item, new ScheduledEventDto(created.Data.Id, created.Data.StartTime, created.Data.IsAllDay)),
            $"Scheduled item as event {created.Data.Id}.");
    }

    private static string Shorten(string value, int max) => value.Length <= max ? value : value[..max];

    private static ValidationException Invalid(string message)
        => new(new[] { new ValidationFailure(nameof(ScheduleListItemCommand.Id), message) });
}

/// <summary>
/// Validates <see cref="ScheduleListItemCommand"/>.
/// </summary>
public class ScheduleListItemCommandValidator : AbstractValidator<ScheduleListItemCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduleListItemCommandValidator"/> class.
    /// </summary>
    public ScheduleListItemCommandValidator()
    {
        RuleFor(x => x.CalendarId)
            .GreaterThan(0L).WithMessage("CalendarId must be greater than 0.");

        RuleFor(x => x.EndTime)
            .GreaterThanOrEqualTo(x => x.StartTime).WithMessage("EndTime must be on or after StartTime.");
    }
}
