using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FinOps.Application.Modules.Auth.Dtos;

namespace FinOps.Api.IntegrationTests.Fixtures;

/// <summary>Thin HTTP helper so the tests read as scenarios rather than plumbing.</summary>
public sealed class ApiClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient) => _httpClient = httpClient;

    public async Task<ApiClient> SignInAsync(string email, string password)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest { Email = email, Password = password });

        response.EnsureSuccessStatusCode();

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(SerializerOptions)
            ?? throw new InvalidOperationException("The sign-in response was empty.");

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        return this;
    }

    public Task<HttpResponseMessage> GetAsync(string path)
    {
        return _httpClient.GetAsync(path);
    }

    public Task<HttpResponseMessage> PostAsync<TBody>(string path, TBody body)
    {
        return _httpClient.PostAsJsonAsync(path, body, SerializerOptions);
    }

    public Task<HttpResponseMessage> PostAsync(string path)
    {
        return _httpClient.PostAsync(path, content: null);
    }

    public Task<HttpResponseMessage> PutAsync<TBody>(string path, TBody body)
    {
        return _httpClient.PutAsJsonAsync(path, body, SerializerOptions);
    }

    public Task<HttpResponseMessage> DeleteAsync(string path)
    {
        return _httpClient.DeleteAsync(path);
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return await response.Content.ReadFromJsonAsync<T>(SerializerOptions)
            ?? throw new InvalidOperationException($"The response body was empty: {response.StatusCode}.");
    }

    public static async Task<ApiErrorResponse> ReadErrorAsync(HttpResponseMessage response)
    {
        return await ReadAsync<ApiErrorResponse>(response);
    }
}
