#nullable enable
using Application.Common.Exceptions;
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerLists.Dtos;
using Application.PlannerLists.Queries.GetPlannerListById;
using Application.PlannerLists.Queries.GetPlannerLists;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for the wishlist and bucket list item fields on add and update.
/// </summary>
public class WishlistBucketFieldTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private readonly AddPlannerListItemCommandValidator _addValidator = new();
    private readonly UpdatePlannerListItemCommandValidator _updateValidator = new();

    /// <summary>
    /// Verifies that a priced wishlist item keeps its price, currency, priority and url.
    /// </summary>
    [Fact]
    public async Task Add_PricedWishlistItem_ReturnsItsValues()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var command = new AddPlannerListItemCommand
        {
            ListId = list.Id,
            Text = "Google Pixel 9",
            Price = 3999.00m,
            Currency = "myr",
            Priority = "HIGH",
            Url = "https://store.google.com/pixel_9"
        };

        Assert.True(_addValidator.Validate(command).IsValid);
        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(command, CancellationToken.None);

        Assert.Equal(3999.00m, result.Data!.Price);
        Assert.Equal("MYR", result.Data.Currency);
        Assert.Equal("high", result.Data.Priority);
        Assert.Equal("https://store.google.com/pixel_9", result.Data.Url);
        Assert.Null(result.Data.Category);
    }

    /// <summary>
    /// Verifies that a wishlist item without a priority gets medium, and other kinds get none.
    /// </summary>
    [Fact]
    public async Task Add_DefaultsPriorityToMedium_OnlyForWishlists()
    {
        await using var context = TestDbContextFactory.Create();
        var wishlist = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var general = await ListSeed.ListAsync(context, Owner, "To do");
        var handler = new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None);

        var wish = await handler.Handle(new AddPlannerListItemCommand { ListId = wishlist.Id, Text = "Desk" }, CancellationToken.None);
        var task = await handler.Handle(new AddPlannerListItemCommand { ListId = general.Id, Text = "Call" }, CancellationToken.None);

        Assert.Equal("medium", wish.Data!.Priority);
        Assert.Null(task.Data!.Priority);
    }

    /// <summary>
    /// Verifies that a bucket item keeps its category and target date.
    /// </summary>
    [Fact]
    public async Task Add_BucketItem_ReturnsCategoryAndTargetDate()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Bucket list", ListKind.Bucket);
        var command = new AddPlannerListItemCommand
        {
            ListId = list.Id,
            Text = "See Mount Fuji",
            Category = "travel",
            TargetDate = new DateOnly(2027, 4, 1)
        };

        Assert.True(_addValidator.Validate(command).IsValid);
        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(command, CancellationToken.None);

        Assert.Equal("travel", result.Data!.Category);
        Assert.Equal(new DateOnly(2027, 4, 1), result.Data.TargetDate);
        Assert.Null(result.Data.Priority);
    }

    /// <summary>
    /// Verifies each malformed field the validator turns into a 400.
    /// </summary>
    /// <param name="field">The field expected to fail.</param>
    /// <param name="price">The price.</param>
    /// <param name="currency">The currency.</param>
    /// <param name="url">The url.</param>
    /// <param name="priority">The priority.</param>
    /// <param name="category">The category.</param>
    [Theory]
    [InlineData("Currency", 10.0, null, null, null, null)]
    [InlineData("Currency", 10.0, "RM", null, null, null)]
    [InlineData("Price", -1.0, "MYR", null, null, null)]
    [InlineData("Price", 1.234, "MYR", null, null, null)]
    [InlineData("Url", null, null, "not a link", null, null)]
    [InlineData("Url", null, null, "ftp://example.com/file", null, null)]
    [InlineData("Priority", null, null, null, "urgent", null)]
    [InlineData("Category", null, null, null, null, "shopping")]
    public void Validator_RejectsMalformedFields(
        string field, double? price, string? currency, string? url, string? priority, string? category)
    {
        var add = new AddPlannerListItemCommand
        {
            ListId = 1,
            Text = "Item",
            Price = price is { } p ? (decimal)p : null,
            Currency = currency,
            Url = url,
            Priority = priority,
            Category = category
        };
        var update = new UpdatePlannerListItemCommand
        {
            Id = 1,
            Text = "Item",
            Price = add.Price,
            Currency = currency,
            Url = url,
            Priority = priority,
            Category = category
        };

        Assert.Contains(_addValidator.Validate(add).Errors, e => e.PropertyName == field);
        Assert.Contains(_updateValidator.Validate(update).Errors, e => e.PropertyName == field);
    }

    /// <summary>
    /// Verifies that a too-long url is rejected.
    /// </summary>
    [Fact]
    public void Validator_RejectsTooLongUrl()
    {
        var command = new AddPlannerListItemCommand { ListId = 1, Text = "Item", Url = "https://e.com/" + new string('a', 2048) };

        Assert.Contains(_addValidator.Validate(command).Errors, e => e.PropertyName == "Url");
    }

    /// <summary>
    /// Verifies that a zero price is allowed.
    /// </summary>
    [Fact]
    public void Validator_AcceptsFreeItem()
    {
        var command = new AddPlannerListItemCommand { ListId = 1, Text = "Sticker", Price = 0m, Currency = "MYR" };

        Assert.True(_addValidator.Validate(command).IsValid);
    }

    /// <summary>
    /// Verifies that fields of another kind are rejected on add and nothing is created.
    /// </summary>
    /// <param name="kind">The list kind.</param>
    /// <param name="field">The field set on the item.</param>
    [Theory]
    [InlineData(ListKind.General, "Price")]
    [InlineData(ListKind.Grocery, "Url")]
    [InlineData(ListKind.Bucket, "Priority")]
    [InlineData(ListKind.Wishlist, "Category")]
    [InlineData(ListKind.General, "TargetDate")]
    public async Task Add_RejectsFieldsOfAnotherKind(ListKind kind, string field)
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "List", kind);
        var command = WithField(new AddPlannerListItemCommand { ListId = list.Id, Text = "Item" }, field);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            new AddPlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None).Handle(command, CancellationToken.None));

        Assert.Contains(field, ex.Errors.Keys);
        Assert.Empty(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies that update rejects fields of another kind and leaves the item unchanged.
    /// </summary>
    [Fact]
    public async Task Update_RejectsCategoryOnWishlistItem_AndKeepsItem()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await ListSeed.ItemAsync(context, list, "Desk");

        await Assert.ThrowsAsync<ValidationException>(() =>
            new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None)
                .Handle(new UpdatePlannerListItemCommand { Id = item.Id, Text = "Chair", Category = "travel" }, CancellationToken.None));

        Assert.Equal("Desk", context.PlannerListItems.Single().Text);
    }

    /// <summary>
    /// Verifies that update replaces the wishlist fields and keeps medium when no priority is sent.
    /// </summary>
    [Fact]
    public async Task Update_ReplacesWishlistFields()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await ListSeed.ItemAsync(context, list, "Desk");
        var handler = new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), TestImages.None);

        var priced = await handler.Handle(
            new UpdatePlannerListItemCommand { Id = item.Id, Text = "Desk", Price = 899m, Currency = "MYR", Priority = "low" },
            CancellationToken.None);
        var cleared = await handler.Handle(new UpdatePlannerListItemCommand { Id = item.Id, Text = "Desk" }, CancellationToken.None);

        Assert.Equal(899m, priced.Data!.Price);
        Assert.Equal("low", priced.Data.Priority);
        Assert.Null(cleared.Data!.Price);
        Assert.Null(cleared.Data.Currency);
        Assert.Equal("medium", cleared.Data.Priority);
    }

    /// <summary>
    /// Verifies that checking a bucket item records the done note and unchecking clears both date and note.
    /// </summary>
    [Fact]
    public async Task Check_BucketItemWithNote_ThenUncheckClearsIt()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Bucket list", ListKind.Bucket);
        var item = await ListSeed.ItemAsync(context, list, "Learn to swim");
        var today = new DateTime(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);
        var handler = new SetPlannerListItemCheckedCommandHandler(context, new TestUser(Owner), new FixedClock(today));

        var done = await handler.Handle(
            new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true, DoneNote = "Finished the 10-week course" },
            CancellationToken.None);
        var reopened = await handler.Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = false }, CancellationToken.None);

        Assert.True(done.Data!.IsChecked);
        Assert.Equal(today, done.Data.CheckedAt);
        Assert.Equal("Finished the 10-week course", done.Data.DoneNote);
        Assert.False(reopened.Data!.IsChecked);
        Assert.Null(reopened.Data.CheckedAt);
        Assert.Null(reopened.Data.DoneNote);
    }

    /// <summary>
    /// Verifies that a done note on a non-bucket item is rejected and the item stays unchecked.
    /// </summary>
    [Fact]
    public async Task Check_WithNoteOnWishlistItem_IsRejected()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await ListSeed.ItemAsync(context, list, "Desk");
        var handler = new SetPlannerListItemCheckedCommandHandler(context, new TestUser(Owner), new FixedClock(DateTime.UtcNow));

        var ex = await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true, DoneNote = "Bought" },
            CancellationToken.None));

        Assert.Contains("DoneNote", ex.Errors.Keys);
        Assert.False(context.PlannerListItems.Single().IsChecked);
    }

    /// <summary>
    /// Verifies the done note length limit and that a note is refused on uncheck.
    /// </summary>
    [Fact]
    public void CheckValidator_RejectsLongNote_AndNoteOnUncheck()
    {
        var validator = new SetPlannerListItemCheckedCommandValidator();

        Assert.False(validator.Validate(new SetPlannerListItemCheckedCommand { Id = 1, IsChecked = true, DoneNote = new string('a', 1001) }).IsValid);
        Assert.False(validator.Validate(new SetPlannerListItemCheckedCommand { Id = 1, IsChecked = false, DoneNote = "x" }).IsValid);
        Assert.True(validator.Validate(new SetPlannerListItemCheckedCommand { Id = 1, IsChecked = true, DoneNote = new string('a', 1000) }).IsValid);
    }

    /// <summary>
    /// Verifies the spec scenario: unchecked prices summed per currency, checked and unpriced items left out.
    /// </summary>
    [Fact]
    public async Task Lists_WishlistUnboughtTotals_GroupedByCurrency()
    {
        await using var context = TestDbContextFactory.Create();
        var wishlist = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var general = await ListSeed.ListAsync(context, Owner, "To do", sortOrder: 1);
        var bought = new PlannerListItem { ListId = wishlist.Id, Text = "Standing Desk", Price = 899.00m, Currency = "MYR" };
        bought.Check(DateTime.UtcNow);
        context.PlannerListItems.AddRange(
            new PlannerListItem { ListId = wishlist.Id, Text = "Pixel 9", Price = 3999.00m, Currency = "MYR" },
            new PlannerListItem { ListId = wishlist.Id, Text = "Watch", Price = 1099.00m, Currency = "MYR" },
            new PlannerListItem { ListId = wishlist.Id, Text = "Book", Price = 50.00m, Currency = "USD" },
            new PlannerListItem { ListId = wishlist.Id, Text = "Someday" },
            bought);
        await context.SaveChangesAsync(CancellationToken.None);
        var expected = new[] { new CurrencyAmountDto("MYR", 5098.00m), new CurrencyAmountDto("USD", 50.00m) };

        var all = await new GetPlannerListsQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListsQuery(), CancellationToken.None);
        var one = await new GetPlannerListByIdQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListByIdQuery { Id = wishlist.Id }, CancellationToken.None);

        Assert.Equal(expected, all.Data!.Single(l => l.Id == wishlist.Id).UnboughtTotals);
        Assert.Null(all.Data!.Single(l => l.Id == general.Id).UnboughtTotals);
        Assert.Equal(expected, one.Data!.UnboughtTotals);
    }

    /// <summary>
    /// Verifies that a wishlist with nothing priced reports an empty total.
    /// </summary>
    [Fact]
    public async Task ListById_EmptyWishlist_HasEmptyTotals()
    {
        await using var context = TestDbContextFactory.Create();
        var wishlist = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);

        var one = await new GetPlannerListByIdQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListByIdQuery { Id = wishlist.Id }, CancellationToken.None);

        Assert.NotNull(one.Data!.UnboughtTotals);
        Assert.Empty(one.Data.UnboughtTotals!);
    }

    private static T WithField<T>(T command, string field)
        where T : class
    {
        var values = new Dictionary<string, object>
        {
            ["Price"] = 10m,
            ["Currency"] = "MYR",
            ["Url"] = "https://example.com",
            ["Priority"] = "high",
            ["Category"] = "travel",
            ["TargetDate"] = new DateOnly(2027, 1, 1)
        };
        typeof(T).GetProperty(field)!.SetValue(command, values[field]);
        return command;
    }
}
