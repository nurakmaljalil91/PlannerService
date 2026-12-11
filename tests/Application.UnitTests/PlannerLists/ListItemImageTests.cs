#nullable enable
using Application.Common.Exceptions;
using Application.PlannerListItems.Commands.AddPlannerListItem;
using Application.PlannerListItems.Commands.DeletePlannerListItem;
using Application.PlannerListItems.Commands.SetPlannerListItemChecked;
using Application.PlannerListItems.Commands.UpdatePlannerListItem;
using Application.PlannerLists.Commands.ClearDoneItems;
using Application.PlannerLists.Commands.DeletePlannerList;
using Application.UnitTests.TestInfrastructure;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.PlannerLists;

/// <summary>
/// Tests for list item images: attaching, checking ownership and kind, and cleaning up unused files.
/// </summary>
public class ListItemImageTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    /// <summary>
    /// Verifies that wishlist and bucket items store the file id and the URL FileService reports.
    /// </summary>
    [Theory]
    [InlineData(ListKind.Wishlist)]
    [InlineData(ListKind.Bucket)]
    public async Task Add_WithOwnImage_StoresFileIdAndFileServiceUrl(ListKind kind)
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Pictures", kind);

        var result = await Add(context, files, list, imageFileId: 11);

        Assert.Equal(11, result.ImageFileId);
        Assert.Equal("https://media.test/images/11.jpg", result.ImageUrl);
    }

    /// <summary>
    /// Verifies that grocery and general items reject an image without calling FileService.
    /// </summary>
    [Theory]
    [InlineData(ListKind.Grocery)]
    [InlineData(ListKind.General)]
    public async Task Add_ImageOnOtherKinds_IsRejected(ListKind kind)
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Plain", kind);

        await Assert.ThrowsAsync<ValidationException>(() => Add(context, files, list, imageFileId: 11));

        Assert.False(await context.PlannerListItems.AnyAsync());
        Assert.Empty(files.LookedUp);
    }

    /// <summary>
    /// Verifies that a file FileService does not show the caller is rejected.
    /// </summary>
    [Fact]
    public async Task Add_FileNotVisibleToCaller_IsRejected()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient(); // FileService hides other users' files.
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);

        await Assert.ThrowsAsync<ValidationException>(() => Add(context, files, list, imageFileId: 99));

        Assert.False(await context.PlannerListItems.AnyAsync());
    }

    /// <summary>
    /// Verifies that a file that is not an image is rejected.
    /// </summary>
    [Fact]
    public async Task Add_FileThatIsNotAnImage_IsRejected()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(12, "Document");
        var list = await ListSeed.ListAsync(context, Owner, "Someday", ListKind.Bucket);

        await Assert.ThrowsAsync<ValidationException>(() => Add(context, files, list, imageFileId: 12));

        Assert.False(await context.PlannerListItems.AnyAsync());
    }

    /// <summary>
    /// Verifies that a FileService failure while attaching fails the request and keeps the old image.
    /// </summary>
    [Fact]
    public async Task Update_WhenFileServiceIsDown_FailsAndKeepsPreviousImage()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11).WithFile(12);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await Add(context, files, list, imageFileId: 11);
        files.FailLookups = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Update(context, files, item.Id, imageFileId: 12));

        var stored = await context.PlannerListItems.AsNoTracking().SingleAsync();
        Assert.Equal(11, stored.ImageFileId);
        Assert.Empty(files.Deleted);
    }

    /// <summary>
    /// Verifies that replacing an image deletes the old file.
    /// </summary>
    [Fact]
    public async Task Update_ReplacingImage_DeletesOldFileAfterSaving()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11).WithFile(12);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await Add(context, files, list, imageFileId: 11);

        var result = await Update(context, files, item.Id, imageFileId: 12);

        Assert.Equal(12, result.ImageFileId);
        Assert.Equal("https://media.test/images/12.jpg", result.ImageUrl);
        Assert.Equal([11L], files.Deleted);
    }

    /// <summary>
    /// Verifies that removing an image deletes its file.
    /// </summary>
    [Fact]
    public async Task Update_ClearingImage_DeletesFile()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Someday", ListKind.Bucket);
        var item = await Add(context, files, list, imageFileId: 11);

        var result = await Update(context, files, item.Id, imageFileId: null);

        Assert.Null(result.ImageFileId);
        Assert.Null(result.ImageUrl);
        Assert.Equal([11L], files.Deleted);
    }

    /// <summary>
    /// Verifies that an update keeping the same image neither looks it up nor deletes it.
    /// </summary>
    [Fact]
    public async Task Update_KeepingSameImage_DoesNotLookUpOrDelete()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await Add(context, files, list, imageFileId: 11);
        files.LookedUp.Clear();

        var result = await Update(context, files, item.Id, imageFileId: 11, text: "Standing desk, oak");

        Assert.Equal("Standing desk, oak", result.Text);
        Assert.Equal(11, result.ImageFileId);
        Assert.Empty(files.LookedUp);
        Assert.Empty(files.Deleted);
    }

    /// <summary>
    /// Verifies that a failed cleanup does not fail the update.
    /// </summary>
    [Fact]
    public async Task Update_CleanupFailure_StillSavesAndSucceeds()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        var item = await Add(context, files, list, imageFileId: 11);
        files.FailDeletes = true;

        var result = await Update(context, files, item.Id, imageFileId: null);

        Assert.Null(result.ImageFileId);
        Assert.Null((await context.PlannerListItems.AsNoTracking().SingleAsync()).ImageFileId);
    }

    /// <summary>
    /// Verifies that checking an item keeps its image.
    /// </summary>
    [Fact]
    public async Task Check_KeepsImage()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Someday", ListKind.Bucket);
        var item = await Add(context, files, list, imageFileId: 11);

        var result = await new SetPlannerListItemCheckedCommandHandler(context, new TestUser(Owner), new FixedClock(DateTime.UtcNow))
            .Handle(new SetPlannerListItemCheckedCommand { Id = item.Id, IsChecked = true }, CancellationToken.None);

        Assert.True(result.Data!.IsChecked);
        Assert.Equal("https://media.test/images/11.jpg", result.Data.ImageUrl);
    }

    /// <summary>
    /// Verifies that deleting an item deletes its image file.
    /// </summary>
    [Fact]
    public async Task DeleteItem_DeletesItsImage()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Someday", ListKind.Bucket);
        var item = await Add(context, files, list, imageFileId: 11);

        await new DeletePlannerListItemCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new DeletePlannerListItemCommand { Id = item.Id }, CancellationToken.None);

        Assert.False(await context.PlannerListItems.AnyAsync());
        Assert.Equal([11L], files.Deleted);
    }

    /// <summary>
    /// Verifies that deleting a list deletes every item image file.
    /// </summary>
    [Fact]
    public async Task DeleteList_DeletesEveryItemImage()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11).WithFile(12);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        await Add(context, files, list, imageFileId: 11);
        await Add(context, files, list, imageFileId: 12);
        await Add(context, files, list, imageFileId: null);

        await new DeletePlannerListCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new DeletePlannerListCommand { Id = list.Id }, CancellationToken.None);

        Assert.False(await context.PlannerLists.AnyAsync());
        Assert.Equal([11L, 12L], files.Deleted.Order());
    }

    /// <summary>
    /// Verifies that a failed cleanup does not stop the list being deleted.
    /// </summary>
    [Fact]
    public async Task DeleteList_CleanupFailure_StillDeletesList()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient().WithFile(11);
        var list = await ListSeed.ListAsync(context, Owner, "Things to buy", ListKind.Wishlist);
        await Add(context, files, list, imageFileId: 11);
        files.FailDeletes = true;

        var result = await new DeletePlannerListCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new DeletePlannerListCommand { Id = list.Id }, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(await context.PlannerLists.AnyAsync());
    }

    /// <summary>
    /// Verifies that clearing done items deletes their image files.
    /// </summary>
    [Fact]
    public async Task ClearDone_DeletesImagesOfClearedItems()
    {
        await using var context = TestDbContextFactory.Create();
        var files = new FakeFileServiceClient();
        var list = await ListSeed.ListAsync(context, Owner, "Groceries", ListKind.Grocery);
        var item = await ListSeed.ItemAsync(context, list, "Milk", checkedAt: DateTime.UtcNow);
        // An image left over from when the list was a wishlist.
        item.ImageFileId = 21;
        item.ImageUrl = "https://media.test/images/21.jpg";
        await context.SaveChangesAsync(CancellationToken.None);

        await new ClearDoneItemsCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new ClearDoneItemsCommand { Id = list.Id }, CancellationToken.None);

        Assert.Equal([21L], files.Deleted);
    }

    /// <summary>
    /// Verifies that the image file id must be positive.
    /// </summary>
    [Theory]
    [InlineData(0L)]
    [InlineData(-3L)]
    public void Validator_RejectsNonPositiveImageFileId(long imageFileId)
    {
        var command = new AddPlannerListItemCommand { ListId = 1, Text = "Desk", ImageFileId = imageFileId };

        Assert.False(new AddPlannerListItemCommandValidator().Validate(command).IsValid);
    }

    private static async Task<Application.PlannerListItems.Dtos.PlannerListItemDto> Add(
        TestApplicationDbContext context, FakeFileServiceClient files, PlannerList list, long? imageFileId)
    {
        var result = await new AddPlannerListItemCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new AddPlannerListItemCommand { ListId = list.Id, Text = "Standing desk", ImageFileId = imageFileId }, CancellationToken.None);
        return result.Data!;
    }

    private static async Task<Application.PlannerListItems.Dtos.PlannerListItemDto> Update(
        TestApplicationDbContext context, FakeFileServiceClient files, long id, long? imageFileId, string text = "Standing desk")
    {
        var result = await new UpdatePlannerListItemCommandHandler(context, new TestUser(Owner), files.Images())
            .Handle(new UpdatePlannerListItemCommand { Id = id, Text = text, ImageFileId = imageFileId }, CancellationToken.None);
        return result.Data!;
    }
}
