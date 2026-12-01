#nullable enable
using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.Common.Security;
using Application.Common.Models;
using Application.PlannerTasks.Dtos;
using Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.PlannerTasks.Queries.GetPlannerTasks;

/// <summary>
/// Represents a paginated query for retrieving planner tasks, with optional filtering by calendar.
/// </summary>
public class GetPlannerTasksQuery : PaginatedRequest, IRequest<BaseResponse<PaginatedEnumerable<PlannerTaskDto>>>
{
    /// <summary>
    /// Gets or sets an optional calendar identifier to filter tasks by.
    /// </summary>
    public long? CalendarId { get; set; }

    /// <summary>
    /// Gets or sets the optional inclusive start of the visible range to filter tasks by.
    /// </summary>
    public DateTime? RangeStart { get; set; }

    /// <summary>
    /// Gets or sets the optional exclusive end of the visible range to filter tasks by.
    /// </summary>
    public DateTime? RangeEnd { get; set; }

    /// <summary>
    /// Gets or sets an optional completion state to filter tasks by. When <c>null</c>, tasks are returned
    /// whatever their completion state.
    /// </summary>
    public bool? IsCompleted { get; set; }
}

/// <summary>
/// Handles the retrieval of a paginated list of planner tasks.
/// </summary>
public class GetPlannerTasksQueryHandler : IRequestHandler<GetPlannerTasksQuery, BaseResponse<PaginatedEnumerable<PlannerTaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPlannerTasksQueryHandler"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="user">The current authenticated user.</param>
    public GetPlannerTasksQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    /// <summary>
    /// Handles the request to retrieve a paginated list of planner tasks.
    /// </summary>
    /// <param name="request">The query parameters including optional calendar filter, pagination, sorting, and filtering.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A paginated collection of <see cref="PlannerTaskDto"/> instances.</returns>
    public async Task<BaseResponse<PaginatedEnumerable<PlannerTaskDto>>> Handle(
        GetPlannerTasksQuery request,
        CancellationToken cancellationToken)
    {
        var calendarIds = _context.ListedCalendarIds(_user.UserId, request.CalendarId);
        var query = _context.PlannerTasks.Where(t => calendarIds.Contains(t.CalendarId));

        if (request.CalendarId.HasValue)
        {
            query = query.Where(t => t.CalendarId == request.CalendarId.Value);
        }

        if (request.RangeStart.HasValue && request.RangeEnd.HasValue)
        {
            var rangeStart = request.RangeStart.Value;
            var rangeEnd = request.RangeEnd.Value;

            query = query.Where(t =>
                (t.DueDate.HasValue && t.DueDate.Value >= rangeStart && t.DueDate.Value < rangeEnd) ||
                (t.Reminder.HasValue && t.Reminder.Value >= rangeStart && t.Reminder.Value < rangeEnd));
        }

        if (request.IsCompleted.HasValue)
        {
            var isCompleted = request.IsCompleted.Value;
            query = query.Where(t => t.IsCompleted == isCompleted);
        }

        query = query.ApplyFilters(request.Filter);

        query = IsAscendingDueDateSort(request)
            ? query.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id)
            : query.ApplySorting(request.SortBy, request.Descending);

        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.Total <= 0 ? 10 : request.Total;

        var totalCount = await query.CountAsync(cancellationToken);

        var result = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new PlannerTaskDto(t))
            .ToListAsync(cancellationToken);

        var paginatedResult = new PaginatedEnumerable<PlannerTaskDto>(result, totalCount, page, pageSize);

        return BaseResponse<PaginatedEnumerable<PlannerTaskDto>>.Ok(
            paginatedResult,
            $"Successfully retrieved {paginatedResult.Items?.Count() ?? 0} planner tasks.");
    }

    /// <summary>
    /// Determines whether the request asks for ascending due-date ordering, which places undated tasks last.
    /// </summary>
    /// <param name="request">The query request.</param>
    /// <returns><c>true</c> when sorting by due date ascending; otherwise <c>false</c>.</returns>
    private static bool IsAscendingDueDateSort(GetPlannerTasksQuery request)
        => !request.Descending
            && string.Equals(request.SortBy, nameof(PlannerTaskDto.DueDate), StringComparison.OrdinalIgnoreCase);
}
