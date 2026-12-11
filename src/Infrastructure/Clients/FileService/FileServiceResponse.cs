#nullable enable

namespace Infrastructure.Clients.FileService;

/// <summary>
/// FileService's response envelope.
/// </summary>
/// <typeparam name="T">The payload type.</typeparam>
internal sealed class FileServiceResponse<T>
{
    /// <summary>
    /// Gets a value indicating whether the request succeeded.
    /// </summary>
    public bool Success { get; init; }

    /// <summary>
    /// Gets the response message.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Gets the payload.
    /// </summary>
    public T? Data { get; init; }
}
