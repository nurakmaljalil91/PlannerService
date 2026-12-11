#nullable enable
using System.Net;
using Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Infrastructure.Clients.FileService;

/// <summary>
/// Looks up files as the current caller and deletes them as a trusted service.
/// </summary>
internal sealed class FileServiceClient : IFileServiceClient
{
    /// <summary>
    /// The header FileService reads the service API key from.
    /// </summary>
    public const string ApiKeyHeader = "X-Service-Api-Key";

    private readonly IFileServiceApi _api;
    private readonly ICurrentBearerTokenProvider _bearerTokenProvider;
    private readonly FileServiceOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileServiceClient"/> class.
    /// </summary>
    /// <param name="api">The FileService Refit API.</param>
    /// <param name="bearerTokenProvider">The current caller's bearer token.</param>
    /// <param name="options">The FileService settings.</param>
    public FileServiceClient(IFileServiceApi api, ICurrentBearerTokenProvider bearerTokenProvider, IOptions<FileServiceOptions> options)
    {
        _api = api;
        _bearerTokenProvider = bearerTokenProvider;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<StoredFile?> GetFileAsync(long fileId, CancellationToken cancellationToken)
    {
        var response = await _api.GetFileAsync(fileId, _bearerTokenProvider.AuthorizationHeader, cancellationToken);

        // 404: missing or another user's file. 403: the caller's token may not read files.
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"FileService returned {(int)(response.StatusCode ?? HttpStatusCode.InternalServerError)} while looking up file {fileId}.");
        }

        var file = response.Content?.Data;
        if (response.Content?.Success != true || file is null || file.Id != fileId || string.IsNullOrWhiteSpace(file.Url))
        {
            return null;
        }

        return new StoredFile(file.Id, file.Url, file.Category ?? string.Empty);
    }

    /// <inheritdoc />
    public async Task DeleteFileAsync(long fileId, CancellationToken cancellationToken)
    {
        using var response = await _api.DeleteFileAsync(fileId, _options.ApiKey, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound || response.IsSuccessStatusCode)
        {
            return;
        }

        throw new InvalidOperationException($"FileService returned {(int)(response.StatusCode ?? HttpStatusCode.InternalServerError)} while deleting file {fileId}.");
    }
}
