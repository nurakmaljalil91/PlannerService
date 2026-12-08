#nullable enable
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the lists API: the full item lifecycle, cross-user isolation and PAT scope enforcement.
/// </summary>
[Collection("Integration")]
public class ListsControllerIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListsControllerIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory.</param>
    public ListsControllerIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Verifies create list, add, check, uncheck (same item), counts and delete through the HTTP API.
    /// </summary>
    [Fact]
    public async Task ListLifecycle_CreateAddCheckUncheckDelete()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());

        var createList = await client.PostAsJsonAsync("/api/Lists", new { name = "Groceries", kind = "grocery" });
        Assert.Equal(HttpStatusCode.Created, createList.StatusCode);
        var list = (await ReadResponseAsync<Envelope<ListResponse>>(createList)).Data!;
        Assert.Equal("grocery", list.Kind);

        var addEggs = await client.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Eggs", quantity = 10, unit = "pcs" });
        Assert.Equal(HttpStatusCode.Created, addEggs.StatusCode);
        var eggs = (await ReadResponseAsync<Envelope<ItemResponse>>(addEggs)).Data!;
        await client.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Milk" });

        var check = await ReadResponseAsync<Envelope<ItemResponse>>(await client.PostAsync($"/api/ListItems/{eggs.Id}/check", null));
        Assert.True(check.Data!.IsChecked);
        Assert.NotNull(check.Data.CheckedAt);

        var items = await ReadResponseAsync<Envelope<List<ItemResponse>>>(await client.GetAsync($"/api/Lists/{list.Id}/Items"));
        Assert.Equal(new[] { "Milk", "Eggs" }, items.Data!.Select(i => i.Text));

        var lists = await ReadResponseAsync<Envelope<List<ListResponse>>>(await client.GetAsync("/api/Lists"));
        var summary = Assert.Single(lists.Data!);
        Assert.Equal(1, summary.OpenCount);
        Assert.Equal(2, summary.TotalCount);

        var uncheck = await ReadResponseAsync<Envelope<ItemResponse>>(await client.PostAsync($"/api/ListItems/{eggs.Id}/uncheck", null));
        Assert.Equal(eggs.Id, uncheck.Data!.Id);
        Assert.False(uncheck.Data.IsChecked);
        Assert.Null(uncheck.Data.CheckedAt);

        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"/api/ListItems/{eggs.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"/api/Lists/{list.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/Lists/{list.Id}")).StatusCode);
    }

    /// <summary>
    /// Verifies validation errors return 400.
    /// </summary>
    [Fact]
    public async Task InvalidInput_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/Lists", new { name = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/Lists", new { name = "Books", kind = "books" })).StatusCode);

        var list = (await ReadResponseAsync<Envelope<ListResponse>>(await client.PostAsJsonAsync("/api/Lists", new { name = "Packing" }))).Data!;
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Socks", quantity = 0 })).StatusCode);
    }

    /// <summary>
    /// Verifies another user's list and items are reported as not found and are not changed.
    /// </summary>
    [Fact]
    public async Task OtherUsersList_ReturnsNotFound()
    {
        using var owner = CreateAuthenticatedClient(Guid.NewGuid());
        using var stranger = CreateAuthenticatedClient(Guid.NewGuid());
        var list = (await ReadResponseAsync<Envelope<ListResponse>>(await owner.PostAsJsonAsync("/api/Lists", new { name = "Private" }))).Data!;
        var item = (await ReadResponseAsync<Envelope<ItemResponse>>(
            await owner.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Secret" }))).Data!;

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/Lists/{list.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PatchAsJsonAsync($"/api/Lists/{list.Id}", new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Hi" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/ListItems/{item.Id}/check", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/Lists/{list.Id}")).StatusCode);

        var strangerLists = await ReadResponseAsync<Envelope<List<ListResponse>>>(await stranger.GetAsync("/api/Lists"));
        Assert.Empty(strangerLists.Data!);
        var ownerItems = await ReadResponseAsync<Envelope<List<ItemResponse>>>(await owner.GetAsync($"/api/Lists/{list.Id}/Items"));
        Assert.False(Assert.Single(ownerItems.Data!).IsChecked);
    }

    /// <summary>
    /// Verifies a PAT-derived token with only <c>planner:read</c> can read lists but gets 403 on writes.
    /// </summary>
    [Fact]
    public async Task ReadOnlyPatToken_CannotWrite()
    {
        var userId = Guid.NewGuid();
        using var interactive = CreateAuthenticatedClient(userId);
        using var readOnly = CreateAuthenticatedClient(userId, "planner:read");
        var list = (await ReadResponseAsync<Envelope<ListResponse>>(await interactive.PostAsJsonAsync("/api/Lists", new { name = "Groceries" }))).Data!;

        Assert.Equal(HttpStatusCode.OK, (await readOnly.GetAsync("/api/Lists")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readOnly.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Eggs" })).StatusCode);

        var items = await ReadResponseAsync<Envelope<List<ItemResponse>>>(await interactive.GetAsync($"/api/Lists/{list.Id}/Items"));
        Assert.Empty(items.Data!);
    }

    /// <summary>
    /// The response envelope.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    public sealed class Envelope<T>
    {
        /// <summary>
        /// Gets or sets the payload.
        /// </summary>
        public T? Data { get; set; }
    }

    /// <summary>
    /// A list as returned by the API.
    /// </summary>
    public sealed class ListResponse
    {
        /// <summary>Gets or sets the id.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the kind.</summary>
        public string? Kind { get; set; }

        /// <summary>Gets or sets the open item count.</summary>
        public int OpenCount { get; set; }

        /// <summary>Gets or sets the total item count.</summary>
        public int TotalCount { get; set; }
    }

    /// <summary>
    /// A list item as returned by the API.
    /// </summary>
    public sealed class ItemResponse
    {
        /// <summary>Gets or sets the id.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string? Text { get; set; }

        /// <summary>Gets or sets whether the item is checked.</summary>
        public bool IsChecked { get; set; }

        /// <summary>Gets or sets when the item was checked.</summary>
        public DateTime? CheckedAt { get; set; }
    }
}
