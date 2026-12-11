#nullable enable
using Application.Common.Interfaces;
using Application.PlannerListItems;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UnitTests.TestInfrastructure;

/// <summary>
/// An in-memory FileService for list item image tests.
/// </summary>
public sealed class FakeFileServiceClient : IFileServiceClient
{
    private readonly Dictionary<long, StoredFile> _files = new();

    /// <summary>
    /// Gets the files that were deleted, in order.
    /// </summary>
    public List<long> Deleted { get; } = [];

    /// <summary>
    /// Gets the files that were looked up, in order.
    /// </summary>
    public List<long> LookedUp { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether lookups fail as if FileService were down.
    /// </summary>
    public bool FailLookups { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether deletes fail as if FileService were down.
    /// </summary>
    public bool FailDeletes { get; set; }

    /// <summary>
    /// Adds a file the caller can see.
    /// </summary>
    /// <param name="id">The file id.</param>
    /// <param name="category">The FileService category.</param>
    /// <returns>This fake.</returns>
    public FakeFileServiceClient WithFile(long id, string category = "Image")
    {
        _files[id] = new StoredFile(id, $"https://media.test/images/{id}.jpg", category);
        return this;
    }

    /// <summary>
    /// Creates the image helper backed by this fake.
    /// </summary>
    /// <returns>The helper.</returns>
    public ListItemImages Images() => new(this, NullLogger<ListItemImages>.Instance);

    /// <inheritdoc />
    public Task<StoredFile?> GetFileAsync(long fileId, CancellationToken cancellationToken)
    {
        LookedUp.Add(fileId);
        if (FailLookups)
        {
            throw new InvalidOperationException("FileService unavailable.");
        }

        return Task.FromResult(_files.GetValueOrDefault(fileId));
    }

    /// <inheritdoc />
    public Task DeleteFileAsync(long fileId, CancellationToken cancellationToken)
    {
        if (FailDeletes)
        {
            throw new InvalidOperationException("FileService unavailable.");
        }

        Deleted.Add(fileId);
        _files.Remove(fileId);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Image helpers for tests that do not use images.
/// </summary>
public static class TestImages
{
    /// <summary>
    /// Gets a helper backed by an empty FileService.
    /// </summary>
    public static ListItemImages None => new FakeFileServiceClient().Images();
}
