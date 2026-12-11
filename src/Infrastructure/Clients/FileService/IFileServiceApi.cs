#nullable enable
using Refit;

namespace Infrastructure.Clients.FileService;

/// <summary>
/// Refit contract for the FileService endpoints PlannerService uses.
/// </summary>
internal interface IFileServiceApi
{
    /// <summary>
    /// Gets one file's metadata as the caller identified by <paramref name="authorizationHeader"/>.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="authorizationHeader">The caller's <c>Authorization</c> header value.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The raw API response.</returns>
    [Get("/api/files/{id}")]
    Task<ApiResponse<FileServiceResponse<FileServiceFileDto>>> GetFileAsync(
        long id,
        [Header("Authorization")] string? authorizationHeader,
        CancellationToken cancellationToken);

    /// <summary>
    /// Deletes a file as a trusted service.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="apiKey">The shared service API key.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The raw API response.</returns>
    [Delete("/api/files/{id}")]
    Task<IApiResponse> DeleteFileAsync(
        long id,
        [Header(FileServiceClient.ApiKeyHeader)] string apiKey,
        CancellationToken cancellationToken);
}
