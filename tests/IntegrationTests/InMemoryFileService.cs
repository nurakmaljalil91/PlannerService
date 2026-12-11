#nullable enable
using System.Collections.Concurrent;
using Application.Common.Interfaces;

namespace IntegrationTests;

/// <summary>
/// Stands in for FileService: files are added by tests and deletes are recorded.
/// </summary>
public sealed class InMemoryFileService : IFileServiceClient
{
    private readonly ConcurrentDictionary<long, StoredFile> _files = new();
    private readonly ConcurrentBag<long> _deleted = new();
    private long _nextId = 1000;

    /// <summary>
    /// Gets the deleted file ids.
    /// </summary>
    public IReadOnlyCollection<long> Deleted => _deleted.ToArray();

    /// <summary>
    /// Adds a file and returns its id. Files are visible to every caller in these tests;
    /// FileService's own tests cover per-user visibility.
    /// </summary>
    /// <param name="category">The FileService category.</param>
    /// <returns>The new file id.</returns>
    public long Add(string category = "Image")
    {
        var id = Interlocked.Increment(ref _nextId);
        _files[id] = new StoredFile(id, $"https://media.test/images/{id}.jpg", category);
        return id;
    }

    /// <inheritdoc />
    public Task<StoredFile?> GetFileAsync(long fileId, CancellationToken cancellationToken)
        => Task.FromResult(_files.GetValueOrDefault(fileId));

    /// <inheritdoc />
    public Task DeleteFileAsync(long fileId, CancellationToken cancellationToken)
    {
        _files.TryRemove(fileId, out _);
        _deleted.Add(fileId);
        return Task.CompletedTask;
    }
}
