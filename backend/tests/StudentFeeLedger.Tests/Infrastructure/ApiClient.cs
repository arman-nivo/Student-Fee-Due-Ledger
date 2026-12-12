using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StudentFeeLedger.Tests.Infrastructure;

public record ApiResponse<T>(HttpStatusCode Status, T? Body, string Raw)
{
    public bool IsSuccess => (int)Status >= 200 && (int)Status < 300;
}

public sealed class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public ApiClient(HttpClient http)
    {
        _http = http;
    }

    public Task<ApiResponse<T>> GetAsync<T>(string path) => SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Get, path));

    public Task<ApiResponse<T>> PostAsync<T>(string path, object body, string? idempotencyKey = null) =>
        SendAsync<T>(() => Build(HttpMethod.Post, path, body, idempotencyKey));

    public Task<ApiResponse<T>> PatchAsync<T>(string path, object body) =>
        SendAsync<T>(() => Build(HttpMethod.Patch, path, body, null));

    private static HttpRequestMessage Build(HttpMethod method, string path, object body, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return request;
    }

    private async Task<ApiResponse<T>> SendAsync<T>(Func<HttpRequestMessage> requestFactory)
    {
        using var request = requestFactory();
        using var response = await _http.SendAsync(request);
        var raw = await response.Content.ReadAsStringAsync();

        T? body = default;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                body = JsonSerializer.Deserialize<T>(raw, JsonOptions);
            }
            catch (JsonException)
            {
                body = default;
            }
        }

        return new ApiResponse<T>(response.StatusCode, body, raw);
    }
}
