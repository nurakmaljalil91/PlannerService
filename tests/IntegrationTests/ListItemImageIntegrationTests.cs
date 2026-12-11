#nullable enable
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

/// <summary>
/// End-to-end checks of list item images through the HTTP API, with FileService replaced in memory.
/// </summary>
[Collection("Integration")]
public class ListItemImageIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemImageIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory.</param>
    public ListItemImageIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Verifies attaching, replacing and deleting an image through the API.
    /// </summary>
    [Fact]
    public async Task WishlistItem_AttachReplaceAndDelete_CleansUpFiles()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var list = await PostAsync<IdResponse>(client, "/api/Lists", new { name = "Things to buy", kind = "wishlist" });
        var first = Factory.Files.Add();
        var second = Factory.Files.Add();

        var added = await PostAsync<ImageItem>(client, $"/api/Lists/{list.Id}/Items", new { text = "Standing desk", imageFileId = first });
        Assert.Equal(first, added.ImageFileId);
        Assert.Equal($"https://media.test/images/{first}.jpg", added.ImageUrl);

        var replaced = await PutAsync<ImageItem>(client, $"/api/ListItems/{added.Id}", new { text = "Standing desk", imageFileId = second });
        Assert.Equal(second, replaced.ImageFileId);
        Assert.Contains(first, Factory.Files.Deleted);

        var listed = await ReadResponseAsync<WishlistBucketIntegrationTests.Envelope<List<ImageItem>>>(await client.GetAsync($"/api/Lists/{list.Id}/Items"));
        Assert.Equal($"https://media.test/images/{second}.jpg", Assert.Single(listed.Data!).ImageUrl);

        var deleted = await client.DeleteAsync($"/api/ListItems/{added.Id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Contains(second, Factory.Files.Deleted);
    }

    /// <summary>
    /// Verifies that deleting a bucket list deletes its image files.
    /// </summary>
    [Fact]
    public async Task DeletingBucketList_DeletesItsImages()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var list = await PostAsync<IdResponse>(client, "/api/Lists", new { name = "Someday", kind = "bucket" });
        var image = Factory.Files.Add();
        await PostAsync<ImageItem>(client, $"/api/Lists/{list.Id}/Items", new { text = "See Mount Fuji", imageFileId = image });

        var response = await client.DeleteAsync($"/api/Lists/{list.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(image, Factory.Files.Deleted);
    }

    /// <summary>
    /// Verifies that images on grocery items, unknown files and non-images are rejected.
    /// </summary>
    [Fact]
    public async Task InvalidImages_AreRejected()
    {
        using var client = CreateAuthenticatedClient(Guid.NewGuid());
        var wishlist = await PostAsync<IdResponse>(client, "/api/Lists", new { name = "Things to buy", kind = "wishlist" });
        var grocery = await PostAsync<IdResponse>(client, "/api/Lists", new { name = "Groceries", kind = "grocery" });
        var image = Factory.Files.Add();
        var pdf = Factory.Files.Add("Document");

        var onGrocery = await client.PostAsJsonAsync($"/api/Lists/{grocery.Id}/Items", new { text = "Milk", imageFileId = image });
        var unknown = await client.PostAsJsonAsync($"/api/Lists/{wishlist.Id}/Items", new { text = "Desk", imageFileId = 987654 });
        var notImage = await client.PostAsJsonAsync($"/api/Lists/{wishlist.Id}/Items", new { text = "Desk", imageFileId = pdf });

        Assert.Equal(HttpStatusCode.BadRequest, onGrocery.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notImage.StatusCode);
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await ReadResponseAsync<WishlistBucketIntegrationTests.Envelope<T>>(response)).Data!;
    }

    private static async Task<T> PutAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PutAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await ReadResponseAsync<WishlistBucketIntegrationTests.Envelope<T>>(response)).Data!;
    }

    /// <summary>
    /// A created resource's id.
    /// </summary>
    public sealed class IdResponse
    {
        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public long Id { get; set; }
    }

    /// <summary>
    /// The image fields of a list item.
    /// </summary>
    public sealed class ImageItem
    {
        /// <summary>
        /// Gets or sets the item id.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the image file id.
        /// </summary>
        public long? ImageFileId { get; set; }

        /// <summary>
        /// Gets or sets the image URL.
        /// </summary>
        public string? ImageUrl { get; set; }
    }
}
