using System.Net.Http.Json;

namespace SalesClient.Services;

public class SoaGatewayClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public SoaGatewayClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<(int StatusCode, string Body)> SendRawAsync(
        string serviceName,
        HttpMethod method,
        string path,
        object? payload = null,
        string? token = null)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(serviceName);
            using var req = new HttpRequestMessage(method, path);

            if (!string.IsNullOrWhiteSpace(token))
                req.Headers.TryAddWithoutValidation("Authorization", token);

            if (payload != null)
                req.Content = JsonContent.Create(payload);

            using var res = await client.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            return ((int)res.StatusCode, body);
        }
        catch (Exception ex)
        {
            return (503, $"{{\"message\":\"Không thể kết nối tới {serviceName}: {ex.Message}\"}}");
        }
    }

    public async Task<T?> SendJsonAsync<T>(
        string serviceName,
        HttpMethod method,
        string path,
        object? payload = null,
        string? token = null)
    {
        var client = _httpClientFactory.CreateClient(serviceName);
        using var req = new HttpRequestMessage(method, path);

        if (!string.IsNullOrWhiteSpace(token))
            req.Headers.TryAddWithoutValidation("Authorization", token);

        if (payload != null)
            req.Content = JsonContent.Create(payload);

        using var res = await client.SendAsync(req);
        if (!res.IsSuccessStatusCode)
            return default;

        return await res.Content.ReadFromJsonAsync<T>();
    }
}
