#nullable enable
using Application.Common.Exceptions;
using Application.PlannerLists.Commands.CreatePlannerList;
using Application.PlannerLists.Commands.DeletePlannerList;
using Application.PlannerLists.Commands.UpdatePlannerList;
using Application.PlannerLists.Queries.GetPlannerListById;
using Application.PlannerLists.Queries.GetPlannerLists;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for the list command and query handlers, covering creation, archiving, ordering, counts and ownership.
/// </summary>
public class PlannerListHandlerTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    /// <summary>
    /// Verifies that a created list is owned by the caller, uses the requested kind and is placed after existing lists.
    /// </summary>
    [Fact]
    public async Task Create_SetsOwnerKindAndNextSortOrder()
    {
        await using var context = TestDbContextFactory.Create();
        var handler = new CreatePlannerListCommandHandler(context, new TestUser(Owner));

        var first = await handler.Handle(new CreatePlannerListCommand { Name = " Groceries ", Kind = "Grocery" }, CancellationToken.None);
        var second = await handler.Handle(new CreatePlannerListCommand { Name = "Packing" }, CancellationToken.None);

        Assert.Equal("Groceries", first.Data!.Name);
        Assert.Equal("grocery", first.Data.Kind);
        Assert.False(first.Data.IsArchived);
        Assert.Equal(0, first.Data.SortOrder);
        Assert.Equal("general", second.Data!.Kind);
        Assert.Equal(1, second.Data.SortOrder);
        Assert.All(context.PlannerLists, l => Assert.Equal(Owner, l.UserId));
    }

    /// <summary>
    /// Verifies that the list query returns only the caller's lists, hides archived ones by default and orders them.
    /// </summary>
    [Fact]
    public async Task GetLists_ReturnsOwnLists_InOrder_HidingArchivedByDefault()
    {
        await using var context = TestDbContextFactory.Create();
        await ListSeed.ListAsync(context, Owner, "Zoo", sortOrder: 0);
        await ListSeed.ListAsync(context, Owner, "Apples", sortOrder: 0);
        await ListSeed.ListAsync(context, Owner, "First", sortOrder: -1);
        await ListSeed.ListAsync(context, Owner, "Old", archived: true);
        await ListSeed.ListAsync(context, Other, "Not mine");
        var handler = new GetPlannerListsQueryHandler(context, new TestUser(Owner));

        var active = await handler.Handle(new GetPlannerListsQuery(), CancellationToken.None);
        var all = await handler.Handle(new GetPlannerListsQuery { IncludeArchived = true }, CancellationToken.None);

        Assert.Equal(new[] { "First", "Apples", "Zoo" }, active.Data!.Select(l => l.Name));
        Assert.Equal(4, all.Data!.Count);
        Assert.True(all.Data.Single(l => l.Name == "Old").IsArchived);
    }

    /// <summary>
    /// Verifies that lists report open and total item counts.
    /// </summary>
    [Fact]
    public async Task GetLists_ReportsOpenAndTotalCounts()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        await ListSeed.ListAsync(context, Owner, "Empty");
        for (var i = 0; i < 5; i++)
        {
            await ListSeed.ItemAsync(context, list, $"Item {i}", sortOrder: i, checkedAt: i < 2 ? DateTime.UtcNow : null);
        }

        var result = await new GetPlannerListsQueryHandler(context, new TestUser(Owner))
            .Handle(new GetPlannerListsQuery(), CancellationToken.None);

        var groceries = result.Data!.Single(l => l.Name == "Groceries");
        var empty = result.Data!.Single(l => l.Name == "Empty");
        Assert.Equal(3, groceries.OpenCount);
        Assert.Equal(5, groceries.TotalCount);
        Assert.Equal(0, empty.TotalCount);
    }

    /// <summary>
    /// Verifies that updating renames, changes kind and archives, leaving omitted fields unchanged.
    /// </summary>
    [Fact]
    public async Task Update_AppliesProvidedFieldsOnly()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Shopping", sortOrder: 3);
        var handler = new UpdatePlannerListCommandHandler(context, new TestUser(Owner));

        var result = await handler.Handle(
            new UpdatePlannerListCommand { Id = list.Id, Name = "Things to buy", Kind = "wishlist", IsArchived = true },
            CancellationToken.None);

        Assert.Equal("Things to buy", result.Data!.Name);
        Assert.Equal("wishlist", result.Data.Kind);
        Assert.True(result.Data.IsArchived);
        Assert.Equal(3, result.Data.SortOrder);
    }

    /// <summary>
    /// Verifies that deleting a list removes its items too.
    /// </summary>
    [Fact]
    public async Task Delete_RemovesListAndItems()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries");
        await ListSeed.ItemAsync(context, list, "Eggs");
        await ListSeed.ItemAsync(context, list, "Milk");

        await new DeletePlannerListCommandHandler(context, new TestUser(Owner), TestImages.None)
            .Handle(new DeletePlannerListCommand { Id = list.Id }, CancellationToken.None);

        Assert.Empty(context.PlannerLists);
        Assert.Empty(context.PlannerListItems);
    }

    /// <summary>
    /// Verifies that another user's list is reported as not found for read, update and delete, and nothing changes.
    /// </summary>
    [Fact]
    public async Task OtherUsersList_IsNotFound_AndUnchanged()
    {
        await using var context = TestDbContextFactory.Create();
        var list = await ListSeed.ListAsync(context, Other, "Private");
        var caller = new TestUser(Owner);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            new GetPlannerListByIdQueryHandler(context, caller).Handle(new GetPlannerListByIdQuery { Id = list.Id }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            new UpdatePlannerListCommandHandler(context, caller).Handle(new UpdatePlannerListCommand { Id = list.Id, Name = "Mine" }, CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            new DeletePlannerListCommandHandler(context, caller, TestImages.None).Handle(new DeletePlannerListCommand { Id = list.Id }, CancellationToken.None));

        var stored = Assert.Single(context.PlannerLists);
        Assert.Equal("Private", stored.Name);
    }

    /// <summary>
    /// Verifies create validation: name required and at most 200 characters, kind from the fixed set.
    /// </summary>
    /// <param name="name">The list name.</param>
    /// <param name="kind">The list kind.</param>
    /// <param name="valid">Whether the command is expected to be valid.</param>
    [Theory]
    [InlineData("Groceries", null, true)]
    [InlineData("Groceries", "BUCKET", true)]
    [InlineData("", null, false)]
    [InlineData("   ", null, false)]
    [InlineData("Books", "books", false)]
    public void CreateValidator_ChecksNameAndKind(string name, string? kind, bool valid)
    {
        var result = new CreatePlannerListCommandValidator().Validate(new CreatePlannerListCommand { Name = name, Kind = kind });

        Assert.Equal(valid, result.IsValid);
    }

    /// <summary>
    /// Verifies that names longer than 200 characters are rejected on create and update.
    /// </summary>
    [Fact]
    public void Validators_RejectLongNames()
    {
        var name = new string('a', 201);

        Assert.False(new CreatePlannerListCommandValidator().Validate(new CreatePlannerListCommand { Name = name }).IsValid);
        Assert.False(new UpdatePlannerListCommandValidator().Validate(new UpdatePlannerListCommand { Id = 1, Name = name }).IsValid);
        Assert.False(new UpdatePlannerListCommandValidator().Validate(new UpdatePlannerListCommand { Id = 1, Kind = "books" }).IsValid);
        Assert.True(new UpdatePlannerListCommandValidator().Validate(new UpdatePlannerListCommand { Id = 1, IsArchived = true }).IsValid);
    }
}

/// <summary>
/// Seed helpers for list tests.
/// </summary>
internal static class ListSeed
{
    /// <summary>
    /// Adds a list.
    /// </summary>
    public static async Task<PlannerList> ListAsync(
        TestApplicationDbContext context, Guid owner, string name, ListKind kind = ListKind.General, int sortOrder = 0, bool archived = false)
    {
        var list = new PlannerList { UserId = owner, Name = name, Kind = kind, SortOrder = sortOrder, IsArchived = archived };
        context.PlannerLists.Add(list);
        await context.SaveChangesAsync(CancellationToken.None);
        return list;
    }

    /// <summary>
    /// Adds an item, optionally checked at the given time.
    /// </summary>
    public static async Task<PlannerListItem> ItemAsync(
        TestApplicationDbContext context, PlannerList list, string text, int sortOrder = 0, DateTime? checkedAt = null)
    {
        var item = new PlannerListItem { ListId = list.Id, Text = text, SortOrder = sortOrder };
        if (checkedAt is { } at)
        {
            item.Check(at);
        }

        context.PlannerListItems.Add(item);
        await context.SaveChangesAsync(CancellationToken.None);
        return item;
    }
}
