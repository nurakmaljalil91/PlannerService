#nullable enable
using System.Net;

namespace IntegrationTests;

/// <summary>
/// Integration tests for the <see cref="WebAPI.Controllers.PlannerTasksController"/>.
/// </summary>
[Collection("Integration")]
public class PlannerTasksControllerIntegrationTests : ApiTestBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlannerTasksControllerIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">The API factory.</param>
    public PlannerTasksControllerIntegrationTests(ApiFactory factory)
        : base(factory)
    {
    }

    /// <summary>
    /// Verifies that the <c>isCompleted</c> and <c>sortBy</c> query-string parameters are accepted.
    /// </summary>
    /// <param name="isCompleted">The completion filter value.</param>
    [Theory]
    [InlineData("false")]
    [InlineData("true")]
    public async Task GetPlannerTasks_WithIsCompletedQuery_ReturnsOk(string isCompleted)
    {
        using var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/PlannerTasks?isCompleted={isCompleted}&sortBy=DueDate&page=1&total=200");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Verifies that a non-boolean <c>isCompleted</c> value is rejected by model binding, proving the
    /// parameter is bound from the query string.
    /// </summary>
    [Fact]
    public async Task GetPlannerTasks_WithInvalidIsCompleted_ReturnsBadRequest()
    {
        using var client = CreateAuthenticatedClient();

        var response = await client.GetAsync("/api/PlannerTasks?isCompleted=notabool");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
