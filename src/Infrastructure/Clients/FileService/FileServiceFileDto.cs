#nullable enable

namespace Infrastructure.Clients.FileService;

/// <summary>
/// The part of FileService's file metadata PlannerService reads.
/// </summary>
internal sealed class FileServiceFileDto
{
    /// <summary>
    /// Gets the file identifier.
    /// </summary>
    public long Id { get; init; }

    /// <summary>
    /// Gets the public URL of the file.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the category name, such as <c>Image</c>.
    /// </summary>
    public string? Category { get; init; }
}
