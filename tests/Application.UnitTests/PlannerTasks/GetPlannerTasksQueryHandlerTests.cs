using Application.PlannerTasks.Queries.GetPlannerTasks;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;

namespace Application.UnitTests.PlannerTasks;

/// <summary>
/// Unit tests for <see cref="GetPlannerTasksQueryHandler"/>.
/// </summary>
public class GetPlannerTasksQueryHandlerTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    /// <summary>
    /// Verifies that tasks are returned when their due date or reminder is inside the requested range.
    /// </summary>
    [Fact]
    public async Task Handle_RangeFilter_ReturnsTasksWithDueDateOrReminderInRange()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        var rangeStart = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        var rangeEnd = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);

        context.PlannerTasks.AddRange(
            CreateTask("Due In Range", calendar.Id, dueDate: rangeStart.AddDays(1)),
            CreateTask("Reminder In Range", calendar.Id, reminder: rangeStart.AddDays(2)),
            CreateTask("Outside Range", calendar.Id, dueDate: rangeEnd.AddDays(1)),
            CreateTask("Undated", calendar.Id));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new GetPlannerTasksQuery { RangeStart = rangeStart, RangeEnd = rangeEnd, Total = 10 },
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.TotalCount);
        Assert.Contains(result.Data.Items!, t => t.Title == "Due In Range");
        Assert.Contains(result.Data.Items!, t => t.Title == "Reminder In Range");
        Assert.DoesNotContain(result.Data.Items!, t => t.Title == "Outside Range");
        Assert.DoesNotContain(result.Data.Items!, t => t.Title == "Undated");
    }

    /// <summary>
    /// Verifies that calendar and range filters are applied together for planner tasks.
    /// </summary>
    [Fact]
    public async Task Handle_RangeFilterWithCalendarId_ReturnsOnlyMatchingCalendarTasks()
    {
        await using var context = TestDbContextFactory.Create();
        var includedCalendar = await AddCalendarAsync(context);
        var excludedCalendar = await AddCalendarAsync(context);
        var rangeStart = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        var rangeEnd = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);

        context.PlannerTasks.AddRange(
            CreateTask("Included", includedCalendar.Id, dueDate: rangeStart.AddDays(1)),
            CreateTask("Other Calendar", excludedCalendar.Id, dueDate: rangeStart.AddDays(1)));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new GetPlannerTasksQuery
            {
                CalendarId = includedCalendar.Id,
                RangeStart = rangeStart,
                RangeEnd = rangeEnd,
                Total = 10
            },
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        var item = Assert.Single(result.Data.Items!);
        Assert.Equal("Included", item.Title);
    }

    /// <summary>
    /// Verifies that existing list behavior is preserved when no range filter is supplied.
    /// </summary>
    [Fact]
    public async Task Handle_NoRangeFilter_ReturnsPaginatedTasks()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);

        context.PlannerTasks.AddRange(
            CreateTask("First", calendar.Id),
            CreateTask("Second", calendar.Id));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(new GetPlannerTasksQuery { Page = 1, Total = 1 }, CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.TotalCount);
        Assert.Single(result.Data.Items!);
    }

    /// <summary>
    /// Verifies that <c>IsCompleted = false</c> returns only open tasks and counts only them.
    /// </summary>
    [Fact]
    public async Task Handle_IsCompletedFalse_ReturnsOnlyOpenTasks()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        context.PlannerTasks.AddRange(
            CreateTask("Open A", calendar.Id),
            CreateTask("Open B", calendar.Id),
            CreateTask("Done", calendar.Id, isCompleted: true));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new GetPlannerTasksQuery { IsCompleted = false, Page = 1, Total = 1 },
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.TotalCount);
        var item = Assert.Single(result.Data.Items!);
        Assert.False(item.IsCompleted);
    }

    /// <summary>
    /// Verifies that <c>IsCompleted = true</c> returns only completed tasks.
    /// </summary>
    [Fact]
    public async Task Handle_IsCompletedTrue_ReturnsOnlyCompletedTasks()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        context.PlannerTasks.AddRange(
            CreateTask("Open", calendar.Id),
            CreateTask("Done", calendar.Id, isCompleted: true));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new GetPlannerTasksQuery { IsCompleted = true, Total = 10 },
            CancellationToken.None);

        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data.TotalCount);
        Assert.Equal("Done", Assert.Single(result.Data.Items!).Title);
    }

    /// <summary>
    /// Verifies that omitting <c>IsCompleted</c> returns tasks in both completion states.
    /// </summary>
    [Fact]
    public async Task Handle_IsCompletedOmitted_ReturnsAllTasks()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        context.PlannerTasks.AddRange(
            CreateTask("Open", calendar.Id),
            CreateTask("Done", calendar.Id, isCompleted: true));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(new GetPlannerTasksQuery { Total = 10 }, CancellationToken.None);

        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.TotalCount);
    }

    /// <summary>
    /// Verifies that the completion filter combines with the range filter.
    /// </summary>
    [Fact]
    public async Task Handle_IsCompletedFalseWithRange_ReturnsOnlyOpenTasksInRange()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        var rangeStart = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        var rangeEnd = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        context.PlannerTasks.AddRange(
            CreateTask("Open In Range", calendar.Id, dueDate: rangeStart.AddDays(1)),
            CreateTask("Done In Range", calendar.Id, dueDate: rangeStart.AddDays(2), isCompleted: true),
            CreateTask("Open Outside", calendar.Id, dueDate: rangeEnd.AddDays(1)),
            CreateTask("Open Undated", calendar.Id));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new GetPlannerTasksQuery { IsCompleted = false, RangeStart = rangeStart, RangeEnd = rangeEnd, Total = 10 },
            CancellationToken.None);

        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data.TotalCount);
        Assert.Equal("Open In Range", Assert.Single(result.Data.Items!).Title);
    }

    /// <summary>
    /// Verifies that ascending due-date sorting puts undated tasks last and paging follows that order.
    /// </summary>
    [Fact]
    public async Task Handle_SortByDueDateAscending_OrdersUndatedLastAndPagesInOrder()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await AddCalendarAsync(context);
        context.PlannerTasks.AddRange(
            CreateTask("Dec 5", calendar.Id, dueDate: new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc)),
            CreateTask("None", calendar.Id),
            CreateTask("Dec 1", calendar.Id, dueDate: new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        await context.SaveChangesAsync(CancellationToken.None);

        var handler = new GetPlannerTasksQueryHandler(context, new TestUser(Owner));

        var all = await handler.Handle(
            new GetPlannerTasksQuery { SortBy = "DueDate", Total = 10 },
            CancellationToken.None);
        Assert.Equal(new[] { "Dec 1", "Dec 5", "None" }, all.Data!.Items!.Select(t => t.Title));

        var titles = new List<string>();
        for (var page = 1; page <= 3; page++)
        {
            var paged = await handler.Handle(
                new GetPlannerTasksQuery { SortBy = "dueDate", Page = page, Total = 1 },
                CancellationToken.None);
            titles.AddRange(paged.Data!.Items!.Select(t => t.Title!));
        }

        Assert.Equal(new[] { "Dec 1", "Dec 5", "None" }, titles);
    }

    private static async Task<Calendar> AddCalendarAsync(TestApplicationDbContext context)
    {
        var calendar = new Calendar { Title = "Calendar", UserId = Owner };
        context.Calendars.Add(calendar);
        await context.SaveChangesAsync(CancellationToken.None);
        return calendar;
    }

    private static PlannerTask CreateTask(
        string title,
        long calendarId,
        DateTime? dueDate = null,
        DateTime? reminder = null,
        bool isCompleted = false)
        => new()
        {
            IsCompleted = isCompleted,
            Title = title,
            CalendarId = calendarId,
            Priority = PriorityLevel.None,
            DueDate = dueDate,
            Reminder = reminder
        };
}
