#nullable enable
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

/// <summary>
/// Integration tests for wishlist and bucket list items: totals, kind validation and Schedule it.
/// </summary>
[Collection("Integration")]
public class WishlistBucketIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WishlistBucketIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory.</param>
    public WishlistBucketIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Verifies the wishlist unbought total per currency, leaving out bought items.
    /// </summary>
    [Fact]
    public async Task Wishlist_ReportsUnboughtTotalsPerCurrency()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var list = await CreateListAsync(client, "Things to buy", "wishlist");

        var pixel = await AddItemAsync(client, list.Id, new { text = "Google Pixel 9", price = 3999.00m, currency = "MYR", priority = "high", url = "https://store.google.com/pixel_9" });
        await AddItemAsync(client, list.Id, new { text = "Watch", price = 1099.00m, currency = "MYR" });
        await AddItemAsync(client, list.Id, new { text = "Book", price = 50.00m, currency = "USD" });
        var desk = await AddItemAsync(client, list.Id, new { text = "Standing Desk", price = 899.00m, currency = "MYR" });
        await client.PostAsync($"/api/ListItems/{desk.Id}/check", null);

        Assert.Equal("high", pixel.Priority);
        Assert.Equal(3999.00m, pixel.Price);
        var one = await ReadResponseAsync<Envelope<ListResponse>>(await client.GetAsync($"/api/Lists/{list.Id}"));
        var all = await ReadResponseAsync<Envelope<List<ListResponse>>>(await client.GetAsync("/api/Lists"));

        var expected = new[] { ("MYR", 5098.00m), ("USD", 50.00m) };
        Assert.Equal(expected, one.Data!.UnboughtTotals!.Select(t => (t.Currency!, t.Amount)));
        Assert.Equal(expected, all.Data!.Single().UnboughtTotals!.Select(t => (t.Currency!, t.Amount)));
    }

    /// <summary>
    /// Verifies the 400 responses for malformed and wrong-kind fields, and that nothing is created.
    /// </summary>
    [Fact]
    public async Task KindFields_AreValidated()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var wishlist = await CreateListAsync(client, "Things to buy", "wishlist");
        var general = await CreateListAsync(client, "To do", "general");
        var bucket = await CreateListAsync(client, "Bucket list", "bucket");

        await AssertBadRequestAsync(client, wishlist.Id, new { text = "Phone", price = 10m });
        await AssertBadRequestAsync(client, wishlist.Id, new { text = "Phone", url = "not a link" });
        await AssertBadRequestAsync(client, wishlist.Id, new { text = "Trip", category = "travel" });
        await AssertBadRequestAsync(client, general.Id, new { text = "Phone", price = 10m, currency = "MYR" });
        await AssertBadRequestAsync(client, bucket.Id, new { text = "Mall", category = "shopping" });

        var wish = await AddItemAsync(client, wishlist.Id, new { text = "Desk" });
        Assert.Equal("medium", wish.Priority);
        var noteOnWish = await client.PostAsJsonAsync($"/api/ListItems/{wish.Id}/check", new { doneNote = "Bought" });
        Assert.Equal(HttpStatusCode.BadRequest, noteOnWish.StatusCode);

        var items = await ReadResponseAsync<Envelope<List<ItemResponse>>>(await client.GetAsync($"/api/Lists/{general.Id}/Items"));
        Assert.Empty(items.Data!);
    }

    /// <summary>
    /// Verifies a bucket item done with a note, and undone.
    /// </summary>
    [Fact]
    public async Task BucketItem_DoneWithNote_ThenUndone()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var bucket = await CreateListAsync(client, "Bucket list", "bucket");
        var swim = await AddItemAsync(client, bucket.Id, new { text = "Learn to swim", category = "learn", targetDate = "2027-04-01" });
        Assert.Equal("learn", swim.Category);
        Assert.Equal(new DateOnly(2027, 4, 1), swim.TargetDate);

        var done = await ReadResponseAsync<Envelope<ItemResponse>>(
            await client.PostAsJsonAsync($"/api/ListItems/{swim.Id}/check", new { doneNote = "Finished the 10-week course" }));
        var undone = await ReadResponseAsync<Envelope<ItemResponse>>(await client.PostAsync($"/api/ListItems/{swim.Id}/uncheck", null));

        Assert.Equal("Finished the 10-week course", done.Data!.DoneNote);
        Assert.NotNull(done.Data.CheckedAt);
        Assert.Null(undone.Data!.DoneNote);
        Assert.Null(undone.Data.CheckedAt);
    }

    /// <summary>
    /// Verifies Schedule it, then that deleting the event leaves the item unscheduled.
    /// </summary>
    [Fact]
    public async Task Schedule_ThenDeleteEvent_ItemIsUnscheduled()
    {
        var userId = Guid.NewGuid();
        using var client = CreateAuthenticatedClient(userId);
        var calendarId = await SeedCalendarAsync(userId);
        var bucket = await CreateListAsync(client, "Bucket list", "bucket");
        var general = await CreateListAsync(client, "To do", "general");
        var swim = await AddItemAsync(client, bucket.Id, new { text = "Learn to swim" });
        var call = await AddItemAsync(client, general.Id, new { text = "Call the bank" });
        var start = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var body = new { calendarId, startTime = start, endTime = start.AddHours(1), isAllDay = false };

        var notBucket = await client.PostAsJsonAsync($"/api/ListItems/{call.Id}/schedule", body);
        Assert.Equal(HttpStatusCode.BadRequest, notBucket.StatusCode);

        var scheduled = await ReadResponseAsync<Envelope<ItemResponse>>(await client.PostAsJsonAsync($"/api/ListItems/{swim.Id}/schedule", body));
        var scheduledEvent = scheduled.Data!.ScheduledEvent!;
        Assert.Equal(start, scheduledEvent.StartTime.ToUniversalTime());

        var eventResponse = await ReadResponseAsync<Envelope<EventResponse>>(await client.GetAsync($"/api/Events/{scheduledEvent.Id}"));
        Assert.Equal("Learn to swim", eventResponse.Data!.Title);

        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"/api/Events/{scheduledEvent.Id}")).StatusCode);

        var after = await ReadResponseAsync<Envelope<ItemResponse>>(await client.GetAsync($"/api/ListItems/{swim.Id}"));
        Assert.Equal("Learn to swim", after.Data!.Text);
        Assert.Null(after.Data.ScheduledEvent);
    }

    /// <summary>
    /// Verifies that scheduling in another user's calendar is rejected and the item stays unscheduled.
    /// </summary>
    [Fact]
    public async Task Schedule_InOtherUsersCalendar_IsRejected()
    {
        using var owner = CreateAuthenticatedClient(Guid.NewGuid());
        var foreignCalendarId = await SeedCalendarAsync(Guid.NewGuid(), "Theirs");
        var bucket = await CreateListAsync(owner, "Bucket list", "bucket");
        var swim = await AddItemAsync(owner, bucket.Id, new { text = "Learn to swim" });
        var start = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        var response = await owner.PostAsJsonAsync(
            $"/api/ListItems/{swim.Id}/schedule",
            new { calendarId = foreignCalendarId, startTime = start, endTime = start.AddHours(1), isAllDay = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var after = await ReadResponseAsync<Envelope<ItemResponse>>(await owner.GetAsync($"/api/ListItems/{swim.Id}"));
        Assert.Null(after.Data!.ScheduledEvent);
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

    private static async Task AssertBadRequestAsync(HttpClient client, long listId, object body)
        => Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/Lists/{listId}/Items", body)).StatusCode);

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
    /// The parts of a list used here.
    /// </summary>
    public sealed class ListResponse
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the unbought totals.
        /// </summary>
        public List<TotalResponse>? UnboughtTotals { get; set; }
    }

    /// <summary>
    /// An amount in one currency.
    /// </summary>
    public sealed class TotalResponse
    {
        /// <summary>
        /// Gets or sets the currency.
        /// </summary>
        public string? Currency { get; set; }

        /// <summary>
        /// Gets or sets the amount.
        /// </summary>
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// The parts of an item used here.
    /// </summary>
    public sealed class ItemResponse
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the text.
        /// </summary>
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the price.
        /// </summary>
        public decimal? Price { get; set; }

        /// <summary>
        /// Gets or sets the priority.
        /// </summary>
        public string? Priority { get; set; }

        /// <summary>
        /// Gets or sets the category.
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// Gets or sets the target date.
        /// </summary>
        public DateOnly? TargetDate { get; set; }

        /// <summary>
        /// Gets or sets the done note.
        /// </summary>
        public string? DoneNote { get; set; }

        /// <summary>
        /// Gets or sets the checked time.
        /// </summary>
        public DateTime? CheckedAt { get; set; }

        /// <summary>
        /// Gets or sets the scheduled event.
        /// </summary>
        public ScheduledResponse? ScheduledEvent { get; set; }
    }

    /// <summary>
    /// The event an item is scheduled as.
    /// </summary>
    public sealed class ScheduledResponse
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the start time.
        /// </summary>
        public DateTime StartTime { get; set; }
    }

    /// <summary>
    /// The parts of an event used here.
    /// </summary>
    public sealed class EventResponse
    {
        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }
    }
}
