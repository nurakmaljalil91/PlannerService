#nullable enable

namespace Application.Common.Interfaces;

/// <summary>
/// A file stored in FileService, as PlannerService needs it to attach an image to a list item.
/// </summary>
/// <param name="Id">The FileService file identifier.</param>
/// <param name="Url">The public URL of the file.</param>
/// <param name="Category">The FileService category name, such as <c>Image</c>.</param>
public sealed record StoredFile(long Id, string Url, string Category);

/// <summary>
/// Calls FileService to look up and delete files used as list item images.
/// </summary>
public interface IFileServiceClient
{
    /// <summary>
    /// Looks up a file as the current caller, so FileService only returns files the caller uploaded.
    /// </summary>
    /// <param name="fileId">The FileService file identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The file, or <c>null</c> when it does not exist or the caller may not see it.</returns>
    /// <exception cref="InvalidOperationException">When FileService cannot be reached or fails.</exception>
    Task<StoredFile?> GetFileAsync(long fileId, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a file as a trusted service. A file that no longer exists counts as deleted.
    /// </summary>
    /// <param name="fileId">The FileService file identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task that completes when the file is deleted.</returns>
    /// <exception cref="InvalidOperationException">When FileService cannot be reached or fails.</exception>
    Task DeleteFileAsync(long fileId, CancellationToken cancellationToken);
}
