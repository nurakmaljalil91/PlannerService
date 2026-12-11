#nullable enable
using Application.Common.Interfaces;
using Domain.Entities;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using ValidationException = Application.Common.Exceptions.ValidationException;

namespace Application.PlannerListItems;

/// <summary>
/// Attaches FileService images to list items and deletes image files that items no longer use.
/// </summary>
public class ListItemImages
{
    private readonly IFileServiceClient _files;
    private readonly ILogger<ListItemImages> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemImages"/> class.
    /// </summary>
    /// <param name="files">The FileService client.</param>
    /// <param name="logger">The logger for failed cleanups.</param>
    public ListItemImages(IFileServiceClient files, ILogger<ListItemImages> logger)
    {
        _files = files;
        _logger = logger;
    }

    /// <summary>
    /// Sets an item's image to the given file, or clears it when <paramref name="imageFileId"/> is <c>null</c>.
    /// A new file must be an image the caller uploaded; the stored URL is the one FileService reports.
    /// Keeping the same file does not call FileService.
    /// </summary>
    /// <param name="item">The item to change.</param>
    /// <param name="imageFileId">The requested image file, or <c>null</c> for no image.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The file the item used before when it is replaced or removed, so it can be deleted after saving; otherwise <c>null</c>.</returns>
    /// <exception cref="ValidationException">When the file is missing, not the caller's, or not an image.</exception>
    public async Task<long?> SetAsync(PlannerListItem item, long? imageFileId, CancellationToken cancellationToken)
    {
        if (imageFileId == item.ImageFileId)
        {
            return null;
        }

        var previous = item.ImageFileId;

        if (imageFileId is null)
        {
            item.ImageFileId = null;
            item.ImageUrl = null;
            return previous;
        }

        var file = await _files.GetFileAsync(imageFileId.Value, cancellationToken);
        if (file is null)
        {
            throw Invalid("Image file was not found. Upload the image again.");
        }

        if (!string.Equals(file.Category, "Image", StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid("Image file must be an image.");
        }

        item.ImageFileId = file.Id;
        item.ImageUrl = file.Url;
        return previous;
    }

    /// <summary>
    /// Deletes image files that no item uses any more. Failures are logged and never thrown, and the
    /// caller's cancellation is not applied, because the Planner change they follow has already been saved.
    /// </summary>
    /// <param name="fileIds">The files to delete; <c>null</c> entries are skipped.</param>
    /// <returns>A task that completes when every delete has been attempted.</returns>
    public async Task DeleteUnusedAsync(IEnumerable<long?> fileIds)
    {
        foreach (var fileId in fileIds.OfType<long>().Distinct())
        {
            try
            {
                await _files.DeleteFileAsync(fileId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete unused list item image file {FileId}; it is now orphaned in FileService.", fileId);
            }
        }
    }

    private static ValidationException Invalid(string message)
        => new([new ValidationFailure("ImageFileId", message)]);
}
