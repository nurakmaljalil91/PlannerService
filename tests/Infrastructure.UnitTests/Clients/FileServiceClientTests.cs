#nullable enable
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using Application.Common.Interfaces;
using Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Infrastructure.UnitTests.Clients;

/// <summary>
/// Tests the FileService client as registered by <see cref="DependencyInjection"/>, with a fake HTTP handler.
/// </summary>
public class FileServiceClientTests
{
    private const string ApiKey = "service-key";

    /// <summary>
    /// Verifies that lookups send the caller's token and map the file.
    /// </summary>
    [Fact]
    public async Task GetFile_SendsCallerToken_AndReturnsFile()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            """{"success":true,"data":{"id":7,"url":"https://media.test/images/a.jpg","category":"Image"}}""");
        var client = CreateClient(handler);

        var file = await client.GetFileAsync(7, CancellationToken.None);

        Assert.Equal(new StoredFile(7, "https://media.test/images/a.jpg", "Image"), file);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("http://files.test/api/files/7", request.RequestUri!.ToString());
        Assert.Equal("Bearer caller-token", request.Headers.Authorization!.ToString());
        Assert.False(request.Headers.Contains("X-Service-Api-Key"));
    }

    /// <summary>
    /// Verifies that 404 and 403 mean the file is not usable.
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task GetFile_ReturnsNull_WhenNotVisible(HttpStatusCode status)
    {
        var client = CreateClient(new FakeHandler(status, """{"success":false}"""));

        Assert.Null(await client.GetFileAsync(7, CancellationToken.None));
    }

    /// <summary>
    /// Verifies that other FileService errors are thrown.
    /// </summary>
    [Fact]
    public async Task GetFile_Throws_WhenFileServiceFails()
    {
        var client = CreateClient(new FakeHandler(HttpStatusCode.ServiceUnavailable, "{}"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetFileAsync(7, CancellationToken.None));
    }

    /// <summary>
    /// Verifies that deletes send the service API key and no user token.
    /// </summary>
    [Fact]
    public async Task DeleteFile_SendsServiceKey()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{"success":true}""");
        var client = CreateClient(handler);

        await client.DeleteFileAsync(9, CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("http://files.test/api/files/9", request.RequestUri!.ToString());
        Assert.Equal([ApiKey], request.Headers.GetValues("X-Service-Api-Key"));
        Assert.Null(request.Headers.Authorization);
    }

    /// <summary>
    /// Verifies that a file already gone counts as deleted.
    /// </summary>
    [Fact]
    public async Task DeleteFile_TreatsNotFoundAsDeleted()
    {
        var handler = new FakeHandler(HttpStatusCode.NotFound, "{}");
        var client = CreateClient(handler);

        var exception = await Record.ExceptionAsync(() => client.DeleteFileAsync(9, CancellationToken.None));

        Assert.Null(exception);
        Assert.Single(handler.Requests);
    }

    /// <summary>
    /// Verifies that a failed delete is thrown.
    /// </summary>
    [Fact]
    public async Task DeleteFile_Throws_WhenFileServiceFails()
    {
        var client = CreateClient(new FakeHandler(HttpStatusCode.Unauthorized, "{}"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.DeleteFileAsync(9, CancellationToken.None));
    }

    private static IFileServiceClient CreateClient(FakeHandler handler)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<ICurrentBearerTokenProvider>(_ => new CallerToken());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["UseInMemoryDatabase"] = "true",
            ["Services:UserService:BaseUrl"] = "http://users.test",
            ["Services:FileService:BaseUrl"] = "http://files.test",
            ["Services:FileService:ApiKey"] = ApiKey
        }).Build();
        services.AddInfrastructureServices(configuration);
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));

        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<IFileServiceClient>();
    }

    private sealed class CallerToken : ICurrentBearerTokenProvider
    {
        public string? AuthorizationHeader => "Bearer caller-token";
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public FakeHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(_status)
            {
                RequestMessage = request,
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            });
        }
    }
}
