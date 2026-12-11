#nullable enable
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.UnitTests.TestInfrastructure;
using Domain.Enums;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests that adding an item to a grocery list reuses a checked item with the same text.
/// </summary>
public class GroceryReuseOnAddTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateTime Yesterday = new(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies the spec scenario: "eggs " reuses checked "Eggs", unchecks it, applies the quantity and moves it last.
    /// </summary>
    [Fact]
    public async Task Add_TextOfCheckedItem_ReusesIt()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var eggs = await ListSeed.ItemAsync(context, list, "Eggs", sortOrder: 0, checkedAt: Yesterday);
        await ListSeed.ItemAsync(context, list, "Rice", sortOrder: 1);

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "eggs ", Quantity = 10 }, CancellationToken.None);

        Assert.True(result.Data!.Reused);
        Assert.Equal(eggs.Id, result.Data.Id);
        Assert.Equal("Eggs", result.Data.Text);
        Assert.False(result.Data.IsChecked);
        Assert.Null(result.Data.CheckedAt);
        Assert.Equal(10, result.Data.Quantity);
        Assert.Equal(2, result.Data.SortOrder);
        Assert.Equal(2, context.PlannerListItems.Count());
    }

    /// <summary>
    /// Verifies the spec scenario: an open item with the same text is not reused.
    /// </summary>
    [Fact]
    public async Task Add_TextOfOpenItem_CreatesNewItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        await ListSeed.ItemAsync(context, list, "Milk");

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Milk" }, CancellationToken.None);

        Assert.False(result.Data!.Reused);
        Assert.Equal(2, context.PlannerListItems.Count(i => i.Text == "Milk"));
    }

    /// <summary>
    /// Verifies the spec scenario: lists of other kinds never reuse items.
    /// </summary>
    [Fact]
    public async Task Add_OnGeneralList_DoesNotReuse()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Packing");
        await ListSeed.ItemAsync(context, list, "Passport", checkedAt: Yesterday);

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Passport" }, CancellationToken.None);

        Assert.False(result.Data!.Reused);
        Assert.Equal(2, context.PlannerListItems.Count());
    }

    /// <summary>
    /// Verifies that when several checked items match, the most recently checked one is reused.
    /// </summary>
    [Fact]
    public async Task Add_SeveralCheckedMatches_ReusesMostRecentlyChecked()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        await ListSeed.ItemAsync(context, list, "Bread", checkedAt: Yesterday.AddDays(-7));
        var recent = await ListSeed.ItemAsync(context, list, "bread", checkedAt: Yesterday);

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "BREAD" }, CancellationToken.None);

        Assert.Equal(recent.Id, result.Data!.Id);
        Assert.Equal(1, context.PlannerListItems.Count(i => i.IsChecked));
    }

    /// <summary>
    /// Verifies that only the fields sent are changed on the reused item.
    /// </summary>
    [Fact]
    public async Task Add_Reuse_KeepsFieldsThatWereNotSent()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var milk = await ListSeed.ItemAsync(context, list, "Milk", checkedAt: Yesterday);
        milk.Quantity = 2;
        milk.Unit = "L";
        milk.Aisle = GroceryAisle.DairyEggs;
        milk.IsStaple = true;
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Milk", Unit = "carton" }, CancellationToken.None);

        Assert.True(result.Data!.Reused);
        Assert.Equal(2, result.Data.Quantity);
        Assert.Equal("carton", result.Data.Unit);
        Assert.Equal("dairy_eggs", result.Data.Aisle);
        Assert.True(result.Data.IsStaple);
    }
}
