#nullable enable
using Application.Common.Exceptions;
using Application.PlannerLists.Commands.ClearDoneItems;
using Application.PlannerLists.Commands.StartNewTrip;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for the grocery list actions: start a new trip and clear done items.
/// </summary>
public class GroceryListActionTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateTime Earlier = new(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies the spec scenario: checked staples are unchecked, one-offs and open items are left alone.
    /// </summary>
    [Fact]
    public async Task StartNewTrip_UnchecksCheckedStaplesOnly()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var milk = await StapleAsync(context, list, "Milk", sortOrder: 3);
        var bread = await StapleAsync(context, list, "Bread", sortOrder: 1);
        var saffron = await ListSeed.ItemAsync(context, list, "Saffron", sortOrder: 2, checkedAt: Earlier);
        var rice = await ListSeed.ItemAsync(context, list, "Rice", sortOrder: 0);

        var result = await new StartNewTripCommandHandler(context, new TestUser(Owner))
            .Handle(new StartNewTripCommand { Id = list.Id }, CancellationToken.None);

        Assert.Equal(2, result.Data);
        Assert.False(milk.IsChecked);
        Assert.Null(milk.CheckedAt);
        Assert.False(bread.IsChecked);
        Assert.Equal(3, milk.SortOrder);
        Assert.Equal(1, bread.SortOrder);
        Assert.True(saffron.IsChecked);
        Assert.Equal(Earlier, saffron.CheckedAt);
        Assert.False(rice.IsChecked);
    }

    /// <summary>
    /// Verifies the spec scenario: with no checked staples nothing changes and the count is 0.
    /// </summary>
    [Fact]
    public async Task StartNewTrip_NoCheckedStaples_ReportsZero()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var saffron = await ListSeed.ItemAsync(context, list, "Saffron", checkedAt: Earlier);

        var result = await new StartNewTripCommandHandler(context, new TestUser(Owner))
            .Handle(new StartNewTripCommand { Id = list.Id }, CancellationToken.None);

        Assert.Equal(0, result.Data);
        Assert.True(saffron.IsChecked);
    }

    /// <summary>
    /// Verifies the spec scenario: clear done deletes checked one-offs and keeps staples and open items.
    /// </summary>
    [Fact]
    public async Task ClearDone_DeletesCheckedNonStaples()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        await ListSeed.ItemAsync(context, list, "Saffron", checkedAt: Earlier);
        await ListSeed.ItemAsync(context, list, "Candles", checkedAt: Earlier);
        await StapleAsync(context, list, "Milk");
        await ListSeed.ItemAsync(context, list, "Rice");

        var result = await new ClearDoneItemsCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new ClearDoneItemsCommand { Id = list.Id }, CancellationToken.None);

        Assert.Equal(2, result.Data);
        Assert.Equal(new[] { "Milk", "Rice" }, context.PlannerListItems.Select(i => i.Text).OrderBy(t => t).ToArray());
        Assert.True(context.PlannerListItems.Single(i => i.Text == "Milk").IsChecked);
    }

    /// <summary>
    /// Verifies the spec scenarios: both actions are rejected on lists of other kinds and change nothing.
    /// </summary>
    /// <param name="kind">The list kind.</param>
    [Theory]
    [InlineData(ListKind.General)]
    [InlineData(ListKind.Bucket)]
    [InlineData(ListKind.Wishlist)]
    public async Task Actions_OnNonGroceryList_AreRejected(ListKind kind)
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "List", kind);
        var done = await ListSeed.ItemAsync(context, list, "Done thing", checkedAt: Earlier);

        var trip = await Assert.ThrowsAsync<ValidationException>(() => new StartNewTripCommandHandler(context, new TestUser(Owner))
            .Handle(new StartNewTripCommand { Id = list.Id }, CancellationToken.None));
        var clear = await Assert.ThrowsAsync<ValidationException>(() => new ClearDoneItemsCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new ClearDoneItemsCommand { Id = list.Id }, CancellationToken.None));

        Assert.Contains("Kind", trip.Errors.Keys);
        Assert.Contains("Kind", clear.Errors.Keys);
        Assert.True(done.IsChecked);
        Assert.Single(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies the spec scenario: another user's grocery list is not found and nothing changes.
    /// </summary>
    [Fact]
    public async Task Actions_OnAnotherUsersList_AreNotFound()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Guid.NewGuid(), "Their groceries", ListKind.Grocery);
        var milk = await StapleAsync(context, list, "Milk");
        await ListSeed.ItemAsync(context, list, "Saffron", checkedAt: Earlier);

        await Assert.ThrowsAsync<NotFoundException>(() => new StartNewTripCommandHandler(context, new TestUser(Owner))
            .Handle(new StartNewTripCommand { Id = list.Id }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => new ClearDoneItemsCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new ClearDoneItemsCommand { Id = list.Id }, CancellationToken.None));

        Assert.True(milk.IsChecked);
        Assert.Equal(2, context.PlannerListItems.Count());
    }

    private static async Task<PlannerListItem> StapleAsync(
        TestApplicationDbContext context, PlannerList list, string text, int sortOrder = 0)
    {
        var item = await ListSeed.ItemAsync(context, list, text, sortOrder, Earlier);
        item.IsStaple = true;
        await context.SaveChangesAsync(CancellationToken.None);
        return item;
    }
}
