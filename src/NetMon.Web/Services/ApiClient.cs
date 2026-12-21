using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;

namespace NetMon.Web.Services;

/// <summary>API çağrısı sonucu.</summary>
public sealed record ApiResult<T>(bool Success, HttpStatusCode Status, T? Data, string? Error);

/// <summary>NetMon API'sini çağıran istemci; oturumdaki JWT'yi her isteğe ekler.</summary>
public class ApiClient(HttpClient http, IHttpContextAccessor accessor, ILogger<ApiClient> logger)
{
    public const string UnauthorizedKey = "ApiUnauthorized";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken ct) => SendAsync<T>(HttpMethod.Get, path, null, ct);

    public Task<ApiResult<T>> PostAsync<T>(string path, object? body, CancellationToken ct) => SendAsync<T>(HttpMethod.Post, path, body, ct);

    public Task<ApiResult<bool>> PostAsync(string path, object? body, CancellationToken ct) => SendNoContentAsync(HttpMethod.Post, path, body, ct);

    public Task<ApiResult<bool>> PutAsync(string path, object body, CancellationToken ct) => SendNoContentAsync(HttpMethod.Put, path, body, ct);

    public Task<ApiResult<bool>> DeleteAsync(string path, CancellationToken ct) => SendNoContentAsync(HttpMethod.Delete, path, null, ct);

    public async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
        if (response is null) return new(false, HttpStatusCode.ServiceUnavailable, default, "API'ye ulaşılamıyor.");
        if (!response.IsSuccessStatusCode) return new(false, response.StatusCode, default, await ReadErrorAsync(response, ct));

        if (response.Content.Headers.ContentLength == 0 || response.StatusCode == HttpStatusCode.NoContent)
            return new(true, response.StatusCode, default, null);

        var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
        return new(true, response.StatusCode, data, null);
    }

    private async Task<ApiResult<bool>> SendNoContentAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
        if (response is null) return new(false, HttpStatusCode.ServiceUnavailable, false, "API'ye ulaşılamıyor.");
        return response.IsSuccessStatusCode
            ? new(true, response.StatusCode, true, null)
            : new(false, response.StatusCode, false, await ReadErrorAsync(response, ct));
    }

    private async Task<HttpResponseMessage?> SendRawAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        var context = accessor.HttpContext;
        if (context is not null && await context.GetTokenAsync("access_token") is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

        try
        {
            var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized && context is not null && !path.Contains("auth/login"))
                context.Items[UnauthorizedKey] = true;
            return response;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "API çağrısı başarısız: {Method} {Path}", method, path);
            return null;
        }
    }

    /// <summary>ProblemDetails gövdesinden okunabilir bir hata metni çıkarır.</summary>
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var fallback = response.StatusCode switch
        {
            HttpStatusCode.Forbidden => "Bu işlem için yetkiniz yok.",
            HttpStatusCode.NotFound => "Kayıt bulunamadı.",
            HttpStatusCode.Unauthorized => "Oturum geçersiz veya süresi dolmuş.",
            _ => $"İşlem başarısız ({(int)response.StatusCode})."
        };
        try
        {
            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var root = doc.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject().SelectMany(p => p.Value.EnumerateArray().Select(e => e.GetString()));
                return string.Join(" ", messages.Where(m => !string.IsNullOrEmpty(m)));
            }
            if (root.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } d) return d;
        }
        catch (JsonException) { /* gövde JSON değil */ }
        return fallback;
    }
}
