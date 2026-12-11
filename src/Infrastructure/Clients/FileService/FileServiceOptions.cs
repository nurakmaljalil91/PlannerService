#nullable enable

namespace Infrastructure.Clients.FileService;

/// <summary>
/// Settings for calling FileService, bound from <c>Services:FileService</c>.
/// </summary>
public sealed class FileServiceOptions
{
    /// <summary>
    /// The configuration section name.
    /// </summary>
    public const string SectionName = "Services:FileService";

    /// <summary>
    /// Gets or sets the FileService base URL.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the shared service API key FileService accepts in <c>X-Service-Api-Key</c>.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
