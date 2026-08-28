using System.Net;
using System.Net.Http.Json;

namespace Marmite.IntegrationTests;

public sealed class CooksControllerTests : IClassFixture<MarmiteApiFactory>
{
    private readonly MarmiteApiFactory _factory;

    public CooksControllerTests(MarmiteApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_should_return_created_cook()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created!.CookId);
        Assert.Equal(1, created.Status);
    }

    [Fact]
    public async Task Activate_should_activate_pending_cook()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsync(
            $"/api/cooks/{created!.CookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Reject_should_reject_pending_cook()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsync(
            $"/api/cooks/{created!.CookId}/reject",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Suspend_should_suspend_active_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        var activateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            activateResponse.StatusCode);

        var suspendResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/suspend",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            suspendResponse.StatusCode);
    }

    [Fact]
    public async Task Activate_should_reactivate_suspended_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        await ActivateCook(client, created.CookId);

        var suspendResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/suspend",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            suspendResponse.StatusCode);

        var activateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            activateResponse.StatusCode);
    }

    [Fact]
    public async Task Deactivate_should_deactivate_suspended_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        await ActivateCook(client, created.CookId);

        var suspendResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/suspend",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            suspendResponse.StatusCode);

        var deactivateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/deactivate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);
    }

    [Fact]
    public async Task Activate_should_return_bad_request_for_rejected_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        var rejectResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/reject",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            rejectResponse.StatusCode);

        var activateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            activateResponse.StatusCode);
    }

    [Fact]
    public async Task Activate_should_return_bad_request_for_deactivated_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        await ActivateCook(client, created.CookId);

        var suspendResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/suspend",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            suspendResponse.StatusCode);

        var deactivateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/deactivate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            deactivateResponse.StatusCode);

        var activateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            activateResponse.StatusCode);
    }

    [Fact]
    public async Task Deactivate_should_return_bad_request_for_pending_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        var response = await client.PostAsync(
            $"/api/cooks/{created.CookId}/deactivate",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_should_return_bad_request_for_rejected_cook()
    {
        var client = _factory.CreateClient();

        var created = await CreateCook(client);

        var rejectResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/reject",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            rejectResponse.StatusCode);

        var deactivateResponse = await client.PostAsync(
            $"/api/cooks/{created.CookId}/deactivate",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            deactivateResponse.StatusCode);
    }

    [Fact]
    public async Task Suspend_should_return_not_found_for_unknown_cook()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/cooks/{Guid.NewGuid()}/suspend",
            content: null);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_should_return_bad_request_when_transition_is_invalid()
    {
        var client = _factory.CreateClient();

        var createResponse = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            createResponse.StatusCode);

        var created =
            await createResponse.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);

        var response = await client.PostAsync(
            $"/api/cooks/{created!.CookId}/deactivate",
            content: null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    private static async Task<CreateCookResponse> CreateCook(
        HttpClient client)
    {
        var response = await client.PostAsync(
            "/api/cooks",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var created =
            await response.Content
                .ReadFromJsonAsync<CreateCookResponse>();

        Assert.NotNull(created);

        return created!;
    }

    private static async Task ActivateCook(
        HttpClient client,
        Guid cookId)
    {
        var response = await client.PostAsync(
            $"/api/cooks/{cookId}/activate",
            content: null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    private sealed record CreateCookResponse(
        bool Success,
        Guid CookId,
        int Status);
}
