#nullable enable
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Commands.DeletePlannerListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerListItems.Queries.GetPlannerListItemById;
using Application.PlannerListItems.Queries.GetPlannerListItems;
using Application.UnitTests.TestInfrastructure;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for the list item command and query handlers.
/// </summary>
public class PlannerListItemHandlerTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly DateTime Today = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies that new items are unchecked and appended after existing items.
    /// </summary>
    [Fact]
    public async Task Add_AppendsUncheckedItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        await ListSeed.ItemAsync(context, list, "Milk", sortOrder: 4);
        var handler = new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None);

        var result = await handler.Handle(
            new AddPlannerListItemCommand { ListId = list.Id, Text = " Eggs ", Quantity = 10, Unit = "pcs", Note = "  " },
            CancellationToken.None);

        Assert.Equal("Eggs", result.Data!.Text);
        Assert.Equal(10, result.Data.Quantity);
        Assert.Equal("pcs", result.Data.Unit);
        Assert.Null(result.Data.Note);
        Assert.False(result.Data.IsChecked);
        Assert.Equal(5, result.Data.SortOrder);
    }

    /// <summary>
    /// Verifies the listing order: unchecked by sort order, then checked with the most recently checked first.
    /// </summary>
    [Fact]
    public async Task GetItems_OrdersUncheckedBySort_ThenCheckedNewestFirst()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        await ListSeed.ItemAsync(context, list, "C", sortOrder: 0, checkedAt: Today.AddDays(-1));
        await ListSeed.ItemAsync(context, list, "B", sortOrder: 2);
        await ListSeed.ItemAsync(context, list, "D", sortOrder: 3, checkedAt: Today);
        await ListSeed.ItemAsync(context, list, "A", sortOrder: 1);

        var result = await new GetPlannerListItemsQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListItemsQuery { ListId = list.Id }, CancellationToken.None);

        Assert.Equal(new[] { "A", "B", "D", "C" }, result.Data!.Select(i => i.Text));
    }

    /// <summary>
    /// Verifies that checking sets the time, checking again keeps it, and unchecking reuses the same item.
    /// </summary>
    [Fact]
    public async Task CheckAndUncheck_ReusesSameItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        var item = await ListSeed.ItemAsync(context, list, "Eggs");
        var clock = new FixedClock(Today);
        var handler = new SetPlannerListItemCheckedCommandHandler(context, new TestUser(Owner), clock);

        var checkedOnce = await handler.Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true }, CancellationToken.None);
        clock.UtcNow = Today.AddHours(3);
        var checkedTwice = await handler.Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true }, CancellationToken.None);
        var reopened = await handler.Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = false }, CancellationToken.None);

        Assert.Equal(Today, checkedOnce.Data!.CheckedAt);
        Assert.Equal(Today, checkedTwice.Data!.CheckedAt);
        Assert.False(reopened.Data!.IsChecked);
        Assert.Null(reopened.Data.CheckedAt);
        Assert.Equal(item.Id, reopened.Data.Id);
        Assert.Single(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies that update replaces fields, moves the item and does not change its checked state.
    /// </summary>
    [Fact]
    public async Task Update_ReplacesFields_KeepsCheckedState()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        var item = await ListSeed.ItemAsync(context, list, "Egg", checkedAt: Today);

        var result = await new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(
            new UpdatePlannerListItemCommand { Id = item.Id, Text = "Eggs", Quantity = 10, Unit = "pcs", SortOrder = 7 },
            CancellationToken.None);

        Assert.Equal("Eggs", result.Data!.Text);
        Assert.Equal(7, result.Data.SortOrder);
        Assert.True(result.Data.IsChecked);
        Assert.Equal(Today, result.Data.CheckedAt);
    }

    /// <summary>
    /// Verifies that an owned item can be read by id.
    /// </summary>
    [Fact]
    public async Task GetById_ReturnsOwnedItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        var item = await ListSeed.ItemAsync(context, list, "Eggs");

        var result = await new GetPlannerListItemByIdQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListItemByIdQuery { Id = item.Id }, CancellationToken.None);

        Assert.Equal("Eggs", result.Data!.Text);
        Assert.Equal(list.Id, result.Data.ListId);
    }

    /// <summary>
    /// Verifies that deleting removes the item.
    /// </summary>
    [Fact]
    public async Task Delete_RemovesItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        var item = await ListSeed.ItemAsync(context, list, "Eggs");

        await new DeletePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new DeletePlannerListItemCommand { Id = item.Id }, CancellationToken.None);

        Assert.Empty(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies that items in another user's list are not found for every operation and nothing changes.
    /// </summary>
    [Fact]
    public async Task OtherUsersItems_AreNotFound()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Other, "Private");
        var item = await ListSeed.ItemAsync(context, list, "Secret");
        var caller = new TestUser(Owner);

        await Assert.ThrowsAsync<NotFoundException>(() => new AddPlannerListItemCommandHandler(context, caller, TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Mine" }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new GetPlannerListItemsQueryHandler(context, caller)
            .Handle(new GetPlannerListItemsQuery { ListId = list.Id }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new GetPlannerListItemByIdQueryHandler(context, caller)
            .Handle(new GetPlannerListItemByIdQuery { Id = item.Id }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new UpdatePlannerListItemCommandHandler(context, caller, TestImages.None)
            .Handle(new UpdatePlannerListItemCommand { Id = item.Id, Text = "Changed" }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new SetPlannerListItemCheckedCommandHandler(context, caller, new FixedClock(Today))
            .Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new DeletePlannerListItemCommandHandler(context, caller, TestImages.None)
            .Handle(new DeletePlannerListItemCommand { Id = item.Id }, CancellationToken.None));

        var stored = Assert.Single(context.PlannerListItems);
        Assert.Equal("Secret", stored.Text);
        Assert.False(stored.IsChecked);
    }

    /// <summary>
    /// Verifies item validation: text required and at most 500 characters, quantity greater than zero.
    /// </summary>
    /// <param name="text">The item text.</param>
    /// <param name="quantity">The quantity.</param>
    /// <param name="valid">Whether the command is expected to be valid.</param>
    [Theory]
    [InlineData("Eggs", null, true)]
    [InlineData("Eggs", 0.5, true)]
    [InlineData("Eggs", 0.0, false)]
    [InlineData("Eggs", -1.0, false)]
    [InlineData("", null, false)]
    public void Validators_CheckTextAndQuantity(string text, double? quantity, bool valid)
    {
        var qty = (decimal?)quantity;

        Assert.Equal(valid, new AddPlannerListItemCommandValidator()
            .Validate(new AddPlannerListItemCommand { ListId = 1, Text = text, Quantity = qty }).IsValid);
        Assert.Equal(valid, new UpdatePlannerListItemCommandValidator()
            .Validate(new UpdatePlannerListItemCommand { Id = 1, Text = text, Quantity = qty }).IsValid);
    }

    /// <summary>
    /// Verifies that text longer than 500 characters is rejected.
    /// </summary>
    [Fact]
    public void Validator_RejectsLongText()
    {
        Assert.False(new AddPlannerListItemCommandValidator()
            .Validate(new AddPlannerListItemCommand { ListId = 1, Text = new string('x', 501) }).IsValid);
    }
}

/// <summary>
/// A settable clock for list tests.
/// </summary>
internal sealed class FixedClock : IDateTime
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FixedClock"/> class.
    /// </summary>
    public FixedClock(DateTime utcNow) => UtcNow = utcNow;

    /// <inheritdoc />
    public DateTime UtcNow { get; set; }

    /// <inheritdoc />
    public DateTime Now => UtcNow;

    /// <inheritdoc />
    public DateTimeOffset NowOffset => new(UtcNow);
}
