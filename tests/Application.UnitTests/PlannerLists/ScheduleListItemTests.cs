#nullable enable
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Events.Commands.CreateEvent;
using Application.PlannerListItems.Commands.ScheduleListItem;
using Application.PlannerListItems.Queries.GetPlannerListItems;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;
using Mediator;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for scheduling a bucket list item as a Planner event.
/// </summary>
public class ScheduleListItemTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly DateTime Saturday10 = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies that scheduling creates an event titled with the item and links the item to it.
    /// </summary>
    [Fact]
    public async Task Schedule_CreatesEvent_AndLinksItem()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Owner);
        var item = await BucketItemAsync(context, "Learn to swim", note: "Ask about adult classes");

        var result = await Handler(context).Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None);

        var created = context.Events.Single();
        Assert.Equal("Learn to swim", created.Title);
        Assert.Equal("Ask about adult classes", created.Description);
        Assert.Equal(Saturday10, created.StartTime);
        Assert.Equal(created.Id, context.PlannerListItems.Single().EventId);
        Assert.Equal(created.Id, result.Data!.ScheduledEvent!.Id);
        Assert.Equal(Saturday10, result.Data.ScheduledEvent.StartTime);
    }

    /// <summary>
    /// Verifies that scheduling again links a new event and leaves the old one unchanged.
    /// </summary>
    [Fact]
    public async Task Schedule_Again_LinksNewEvent_AndKeepsOld()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Owner);
        var item = await BucketItemAsync(context, "Learn to swim");
        var handler = Handler(context);

        var first = await handler.Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None);
        var second = await handler.Handle(Schedule(item.Id, calendar.Id, Saturday10.AddDays(7)), CancellationToken.None);

        Assert.Equal(2, context.Events.Count());
        Assert.NotEqual(first.Data!.ScheduledEvent!.Id, second.Data!.ScheduledEvent!.Id);
        Assert.Equal(Saturday10, context.Events.Single(e => e.Id == first.Data.ScheduledEvent.Id).StartTime);
        Assert.Equal(second.Data.ScheduledEvent.Id, context.PlannerListItems.Single().EventId);
    }

    /// <summary>
    /// Verifies that items outside bucket lists cannot be scheduled and no event is created.
    /// </summary>
    [Fact]
    public async Task Schedule_NonBucketItem_IsRejected()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Owner);
        var list = await ListSeed.ListAsync(context, Owner, "To do");
        var item = await ListSeed.ItemAsync(context, list, "Call the bank");

        await Assert.ThrowsAsync<ValidationException>(() =>
            Handler(context).Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None));

        Assert.Empty(context.Events);
    }

    /// <summary>
    /// Verifies that a done bucket item cannot be scheduled.
    /// </summary>
    [Fact]
    public async Task Schedule_DoneItem_IsRejected()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Owner);
        var list = await ListSeed.ListAsync(context, Owner, "Bucket list", ListKind.Bucket);
        var item = await ListSeed.ItemAsync(context, list, "Learn to swim", checkedAt: Saturday10);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Handler(context).Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None));

        Assert.Empty(context.Events);
    }

    /// <summary>
    /// Verifies that another user's public calendar gives 403 and a private one 404, with the item left unscheduled.
    /// </summary>
    [Fact]
    public async Task Schedule_InCalendarNotOwned_IsRejected_AndItemStaysUnscheduled()
    {
        await using var context = TestDbContextFactory.Create();
        var publicCalendar = await CalendarAsync(context, Other, isPublic: true);
        var privateCalendar = await CalendarAsync(context, Other);
        var item = await BucketItemAsync(context, "Learn to swim");
        var handler = Handler(context);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(Schedule(item.Id, publicCalendar.Id, Saturday10), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(Schedule(item.Id, privateCalendar.Id, Saturday10), CancellationToken.None));

        Assert.Empty(context.Events);
        Assert.Null(context.PlannerListItems.Single().EventId);
    }

    /// <summary>
    /// Verifies that another user's item is not found.
    /// </summary>
    [Fact]
    public async Task Schedule_OtherUsersItem_IsNotFound()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Other);
        var item = await BucketItemAsync(context, "Learn to swim");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Handler(context, Other).Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None));
    }

    /// <summary>
    /// Verifies that an item whose event is gone reads as not scheduled.
    /// </summary>
    [Fact]
    public async Task Items_WithDeletedEvent_ShowAsNotScheduled()
    {
        await using var context = TestDbContextFactory.Create();
        var calendar = await CalendarAsync(context, Owner);
        var item = await BucketItemAsync(context, "Learn to swim");
        await Handler(context).Handle(Schedule(item.Id, calendar.Id, Saturday10), CancellationToken.None);

        context.Events.Remove(context.Events.Single());
        await context.SaveChangesAsync(CancellationToken.None);

        var items = await new GetPlannerListItemsQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListItemsQuery { ListId = item.ListId }, CancellationToken.None);
        Assert.Null(items.Data!.Single().ScheduledEvent);
    }

    /// <summary>
    /// Verifies the time and calendar rules.
    /// </summary>
    [Fact]
    public void Validator_RejectsEndBeforeStart_AndMissingCalendar()
    {
        var validator = new ScheduleListItemCommandValidator();

        Assert.False(validator.Validate(new ScheduleListItemCommand { Id = 1, CalendarId = 1, StartTime = Saturday10, EndTime = Saturday10.AddHours(-1) }).IsValid);
        Assert.False(validator.Validate(new ScheduleListItemCommand { Id = 1, CalendarId = 0, StartTime = Saturday10, EndTime = Saturday10 }).IsValid);
        Assert.True(validator.Validate(Schedule(1, 1, Saturday10)).IsValid);
    }

    private static ScheduleListItemCommand Schedule(long itemId, long calendarId, DateTime start)
        => new() { Id = itemId, CalendarId = calendarId, StartTime = start, EndTime = start.AddHours(1) };

    private static ScheduleListItemCommandHandler Handler(TestApplicationDbContext context, Guid? user = null)
    {
        var testUser = new TestUser(user ?? Owner);
        return new ScheduleListItemCommandHandler(context, testUser, new EventOnlyMediator(context, testUser));
    }

    private static async Task<Calendar> CalendarAsync(TestApplicationDbContext context, Guid owner, bool isPublic = false)
    {
        var calendar = new Calendar { Title = "Personal", UserId = owner, IsPublic = isPublic };
        context.Calendars.Add(calendar);
        await context.SaveChangesAsync(CancellationToken.None);
        return calendar;
    }

    private static async Task<PlannerListItem> BucketItemAsync(TestApplicationDbContext context, string text, string? note = null)
    {
        var list = await ListSeed.ListAsync(context, Owner, "Bucket list", ListKind.Bucket);
        var item = await ListSeed.ItemAsync(context, list, text);
        item.Note = note;
        await context.SaveChangesAsync(CancellationToken.None);
        return item;
    }

    /// <summary>
    /// Sends <see cref="CreateEventCommand"/> to its real handler, as the app's mediator would.
    /// </summary>
    private sealed class EventOnlyMediator : IMediator
    {
        private readonly IApplicationDbContext _context;
        private readonly IUser _user;

        public EventOnlyMediator(IApplicationDbContext context, IUser user)
        {
            _context = context;
            _user = user;
        }

        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            var command = Assert.IsType<CreateEventCommand>(request);
            object response = await new CreateEventCommandHandler(_context, _user).Handle(command, cancellationToken);
            return (TResponse)response;
        }

        public Task Publish(INotification notification, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
