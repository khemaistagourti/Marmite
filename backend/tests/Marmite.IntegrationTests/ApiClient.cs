using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Marmite.IntegrationTests;

public sealed record ApiResponse(HttpStatusCode Status, JsonElement Body)
{
    public string? Code => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("code", out var c)
        ? c.GetString()
        : null;

    public string Text(string property) => Body.GetProperty(property).GetString()!;

    public Guid Guid(string property) => Body.GetProperty(property).GetGuid();
}

/// <summary>Petit client JSON pour les tests : renvoie le statut et le corps déjà lu.</summary>
public sealed class ApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http) => _http = http;

    public async Task<ApiResponse> SendAsync(
        HttpMethod method,
        string path,
        object? body = null,
        string? token = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();

        var json = string.IsNullOrWhiteSpace(text)
            ? default
            : JsonDocument.Parse(text).RootElement.Clone();

        return new ApiResponse(response.StatusCode, json);
    }

    public Task<ApiResponse> Get(string path, string? token = null)
        => SendAsync(HttpMethod.Get, path, null, token);

    public Task<ApiResponse> Post(string path, object? body = null, string? token = null)
        => SendAsync(HttpMethod.Post, path, body ?? new { }, token);

    public async Task<string> LoginAsync(string email, string password = MarmiteApiFactory.DemoPassword)
    {
        var response = await Post("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.OK, response.Status);

        return response.Text("accessToken");
    }
}
