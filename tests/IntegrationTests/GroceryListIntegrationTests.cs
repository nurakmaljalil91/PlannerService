#nullable enable
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

/// <summary>
/// Integration tests for grocery lists: aisles, staples, new trip, clear done and reuse on add.
/// </summary>
[Collection("Integration")]
public class GroceryListIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GroceryListIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory.</param>
    public GroceryListIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Walks a grocery list through a whole trip and back: add with aisle, mark a staple, check all,
    /// start a new trip, clear done, then add a bought item again.
    /// </summary>
    [Fact]
    public async Task GroceryTrip_RoundTrip()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var list = await CreateListAsync(client, "Groceries", "grocery");

        var milk = await AddItemAsync(client, list.Id, new { text = "Milk", aisle = "dairy_eggs", quantity = 2, unit = "L" });
        var saffron = await AddItemAsync(client, list.Id, new { text = "Saffron", aisle = "pantry" });
        var candles = await AddItemAsync(client, list.Id, new { text = "Candles" });
        Assert.Equal("dairy_eggs", milk.Aisle);
        Assert.False(milk.IsStaple);
        Assert.Null(candles.Aisle);

        var staple = await ReadResponseAsync<Envelope<ItemResponse>>(await client.PutAsJsonAsync(
            $"/api/ListItems/{milk.Id}", new { text = "Milk", aisle = "dairy_eggs", quantity = 2, unit = "L", isStaple = true }));
        Assert.True(staple.Data!.IsStaple);

        foreach (var id in new[] { milk.Id, saffron.Id, candles.Id })
        {
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/ListItems/{id}/check", null)).StatusCode);
        }

        var trip = await ReadResponseAsync<Envelope<int>>(await client.PostAsync($"/api/Lists/{list.Id}/NewTrip", null));
        Assert.Equal(1, trip.Data);
        var afterTrip = await ItemsAsync(client, list.Id);
        Assert.False(afterTrip.Single(i => i.Text == "Milk").IsChecked);
        Assert.True(afterTrip.Single(i => i.Text == "Saffron").IsChecked);

        var cleared = await ReadResponseAsync<Envelope<int>>(await client.PostAsync($"/api/Lists/{list.Id}/ClearDone", null));
        Assert.Equal(2, cleared.Data);
        Assert.Equal(new[] { "Milk" }, (await ItemsAsync(client, list.Id)).Select(i => i.Text));

        await client.PostAsync($"/api/ListItems/{milk.Id}/check", null);
        var again = await client.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = " milk", quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var reused = (await ReadResponseAsync<Envelope<ItemResponse>>(again)).Data!;
        Assert.True(reused.Reused);
        Assert.Equal(milk.Id, reused.Id);
        Assert.False(reused.IsChecked);
        Assert.Equal(1, reused.Quantity);
        Assert.Equal("L", reused.Unit);
        Assert.Single(await ItemsAsync(client, list.Id));

        var fresh = await client.PostAsJsonAsync($"/api/Lists/{list.Id}/Items", new { text = "Bread", aisle = "bakery" });
        Assert.Equal(HttpStatusCode.Created, fresh.StatusCode);
        Assert.False((await ReadResponseAsync<Envelope<ItemResponse>>(fresh)).Data!.Reused);
    }

    /// <summary>
    /// Verifies the 400 responses for grocery fields and actions outside grocery lists.
    /// </summary>
    [Fact]
    public async Task GroceryFieldsAndActions_AreValidated()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var grocery = await CreateListAsync(client, "Groceries", "grocery");
        var wishlist = await CreateListAsync(client, "Things to buy", "wishlist");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/Lists/{grocery.Id}/Items", new { text = "Pepper", aisle = "spices" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/Lists/{wishlist.Id}/Items", new { text = "Apples", aisle = "produce" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/Lists/{wishlist.Id}/Items", new { text = "Desk", isStaple = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/Lists/{wishlist.Id}/NewTrip", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/Lists/{wishlist.Id}/ClearDone", null)).StatusCode);

        Assert.Empty(await ItemsAsync(client, grocery.Id));
        Assert.Empty(await ItemsAsync(client, wishlist.Id));
    }

    /// <summary>
    /// Verifies that a read-only PAT token gets 403 on both grocery actions, and another user gets 404.
    /// </summary>
    [Fact]
    public async Task GroceryActions_RequireWriteScopeAndOwnership()
    {
        var userId = Guid.NewGuid();
        using var interactive = CreateAuthenticatedClient(userId);
        using var readOnly = CreateAuthenticatedClient(userId, "planner:read");
        using var stranger = CreateAuthenticatedClient(Guid.NewGuid());
        var list = await CreateListAsync(interactive, "Groceries", "grocery");
        var saffron = await AddItemAsync(interactive, list.Id, new { text = "Saffron" });
        await interactive.PostAsync($"/api/ListItems/{saffron.Id}/check", null);

        Assert.Equal(HttpStatusCode.Forbidden, (await readOnly.PostAsync($"/api/Lists/{list.Id}/NewTrip", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await readOnly.PostAsync($"/api/Lists/{list.Id}/ClearDone", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/Lists/{list.Id}/NewTrip", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/Lists/{list.Id}/ClearDone", null)).StatusCode);

        Assert.True(Assert.Single(await ItemsAsync(interactive, list.Id)).IsChecked);
    }

    private static async Task<ListResponse> CreateListAsync(HttpClient client, string name, string kind)
    {
        var response = await client.PostAsJsonAsync("/api/Lists", new { name, kind });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadResponseAsync<Envelope<ListResponse>>(response)).Data!;
    }

    private static async Task<ItemResponse> AddItemAsync(HttpClient client, long listId, object body)
    {
        var response = await client.PostAsJsonAsync($"/api/Lists/{listId}/Items", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadResponseAsync<Envelope<ItemResponse>>(response)).Data!;
    }

    private static async Task<List<ItemResponse>> ItemsAsync(HttpClient client, long listId)
        => (await ReadResponseAsync<Envelope<List<ItemResponse>>>(await client.GetAsync($"/api/Lists/{listId}/Items"))).Data!;

    /// <summary>
    /// The response envelope.
    /// </summary>
    /// <typeparam name="T">The data type.</typeparam>
    public sealed class Envelope<T>
    {
        /// <summary>
        /// Gets or sets the data.
        /// </summary>
        public T? Data { get; set; }
    }

    /// <summary>
    /// A list in a response.
    /// </summary>
    public sealed class ListResponse
    {
        /// <summary>
        /// Gets or sets the list id.
        /// </summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// A grocery item in a response.
    /// </summary>
    public sealed class ItemResponse
    {
        /// <summary>
        /// Gets or sets the item id.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the text.
        /// </summary>
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the quantity.
        /// </summary>
        public decimal? Quantity { get; set; }

        /// <summary>
        /// Gets or sets the unit.
        /// </summary>
        public string? Unit { get; set; }

        /// <summary>
        /// Gets or sets the aisle.
        /// </summary>
        public string? Aisle { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item is a staple.
        /// </summary>
        public bool IsStaple { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item is checked.
        /// </summary>
        public bool IsChecked { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the add reused a checked item.
        /// </summary>
        public bool Reused { get; set; }
    }
}
