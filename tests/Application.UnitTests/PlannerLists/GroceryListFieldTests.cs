#nullable enable
using Application.Common.Exceptions;
using Application.PlannerListItems;
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerListItems.Queries.GetPlannerListItems;
using Application.PlannerLists.Commands.UpdatePlannerList;
using Application.UnitTests.TestInfrastructure;
using Domain.Enums;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for the grocery item fields (aisle and staple) on add and update.
/// </summary>
public class GroceryListFieldTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private readonly AddPlannerListItemCommandValidator _addValidator = new();
    private readonly UpdatePlannerListItemCommandValidator _updateValidator = new();

    /// <summary>
    /// Verifies the aisle API names are snake_case and in store-walk order.
    /// </summary>
    [Fact]
    public void Aisles_AreSnakeCaseInStoreWalkOrder()
    {
        Assert.Equal(
            new[] { "produce", "bakery", "meat_fish", "dairy_eggs", "frozen", "pantry", "drinks", "household", "personal_care", "other" },
            ListItemNames.Aisles);
        Assert.Equal(GroceryAisle.PersonalCare, ListItemNames.Parse<GroceryAisle>("Personal_Care"));
    }

    /// <summary>
    /// Verifies the spec scenario: an item added with an aisle is returned with it.
    /// </summary>
    [Fact]
    public async Task Add_GroceryItemWithAisle_ReturnsAisle()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var command = new AddPlannerListItemCommand { ListId = list.Id, Text = "Yogurt", Aisle = "dairy_eggs" };

        Assert.True(_addValidator.Validate(command).IsValid);
        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(command, CancellationToken.None);

        Assert.Equal("dairy_eggs", result.Data!.Aisle);
        Assert.Equal(GroceryAisle.DairyEggs, context.PlannerListItems.Single().Aisle);
        Assert.False(result.Data.Reused);
    }

    /// <summary>
    /// Verifies the spec scenario: an unknown aisle fails validation on add and update.
    /// </summary>
    [Fact]
    public void Validator_RejectsUnknownAisle()
    {
        Assert.Contains(
            _addValidator.Validate(new AddPlannerListItemCommand { ListId = 1, Text = "Pepper", Aisle = "spices" }).Errors,
            e => e.PropertyName == "Aisle");
        Assert.Contains(
            _updateValidator.Validate(new UpdatePlannerListItemCommand { Id = 1, Text = "Pepper", Aisle = "spices" }).Errors,
            e => e.PropertyName == "Aisle");
    }

    /// <summary>
    /// Verifies the spec scenario: an item's aisle can be changed.
    /// </summary>
    [Fact]
    public async Task Update_ChangesAisle()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var item = await ListSeed.ItemAsync(context, list, "Rice");
        item.Aisle = GroceryAisle.Other;
        await context.SaveChangesAsync(CancellationToken.None);

        var result = await new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new UpdatePlannerListItemCommand { Id = item.Id, Text = "Rice", Aisle = "pantry" }, CancellationToken.None);

        Assert.Equal("pantry", result.Data!.Aisle);
    }

    /// <summary>
    /// Verifies the spec scenarios: a staple can be set on edit, and items default to not a staple.
    /// </summary>
    [Fact]
    public async Task Staple_SetOnEdit_AndDefaultsToFalse()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var handler = new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None);
        var milk = await handler.Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Milk" }, CancellationToken.None);
        var saffron = await handler.Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Saffron" }, CancellationToken.None);

        var staple = await new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new UpdatePlannerListItemCommand { Id = milk.Data!.Id, Text = "Milk", IsStaple = true }, CancellationToken.None);

        Assert.True(staple.Data!.IsStaple);
        Assert.False(saffron.Data!.IsStaple);
    }

    /// <summary>
    /// Verifies the spec scenario: grocery fields are rejected on other kinds and nothing is created.
    /// </summary>
    /// <param name="kind">The list kind.</param>
    /// <param name="aisle">The aisle sent.</param>
    /// <param name="isStaple">The staple flag sent.</param>
    /// <param name="field">The field expected to fail.</param>
    [Theory]
    [InlineData(ListKind.Wishlist, "produce", null, "Aisle")]
    [InlineData(ListKind.General, null, true, "IsStaple")]
    [InlineData(ListKind.Bucket, "frozen", null, "Aisle")]
    public async Task Add_RejectsGroceryFieldsOnOtherKinds(ListKind kind, string? aisle, bool? isStaple, string field)
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "List", kind);
        var command = new AddPlannerListItemCommand { ListId = list.Id, Text = "Item", Aisle = aisle, IsStaple = isStaple };

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(command, CancellationToken.None));

        Assert.Contains(field, ex.Errors.Keys);
        Assert.Empty(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies that a staple flag of false is accepted on any kind, so generic clients can send the default.
    /// </summary>
    [Fact]
    public async Task Add_AcceptsStapleFalseOnGeneralList()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Packing");

        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Passport", IsStaple = false }, CancellationToken.None);

        Assert.False(result.Data!.IsStaple);
    }

    /// <summary>
    /// Verifies that update rejects an aisle on a non-grocery item and leaves it unchanged.
    /// </summary>
    [Fact]
    public async Task Update_RejectsAisleOnWishlistItem_AndKeepsItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await ListSeed.ItemAsync(context, list, "Desk");

        await Assert.ThrowsAsync<ValidationException>(() =>
            new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
                .Handle(new UpdatePlannerListItemCommand { Id = item.Id, Text = "Chair", Aisle = "household" }, CancellationToken.None));

        Assert.Equal("Desk", context.PlannerListItems.Single().Text);
    }

    /// <summary>
    /// Verifies the spec scenario: changing a grocery list's kind and back keeps aisles and staples.
    /// </summary>
    [Fact]
    public async Task ChangeKindAndBack_KeepsAisleAndStaple()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(
            new AddPlannerListItemCommand { ListId = list.Id, Text = "Milk", Aisle = "dairy_eggs", IsStaple = true },
            CancellationToken.None);
        var updateList = new UpdatePlannerListCommandHandler(context, new TestUser(Owner));

        await updateList.Handle(new UpdatePlannerListCommand { Id = list.Id, Name = "Groceries", Kind = "general" }, CancellationToken.None);
        await updateList.Handle(new UpdatePlannerListCommand { Id = list.Id, Name = "Groceries", Kind = "grocery" }, CancellationToken.None);
        var items = await new GetPlannerListItemsQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListItemsQuery { ListId = list.Id }, CancellationToken.None);

        var milk = Assert.Single(items.Data!);
        Assert.Equal("dairy_eggs", milk.Aisle);
        Assert.True(milk.IsStaple);
    }
}
