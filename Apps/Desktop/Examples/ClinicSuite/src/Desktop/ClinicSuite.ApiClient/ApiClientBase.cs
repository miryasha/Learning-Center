using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClinicSuite.ApiClient;

/// <summary>
/// What every typed client needs: send, check the answer, and turn failures into an <see cref="ApiException"/> with a
/// message for the user. The typed clients stay one line per endpoint.
/// </summary>
public abstract class ApiClientBase(HttpClient http)
{
    protected async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await SendAsync(() => http.GetAsync(url, ct));
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<T>(response, ct);
    }

    /// <summary>Like GetAsync, but 404 Not Found gives null instead of an error.</summary>
    protected async Task<T?> GetOrNullAsync<T>(string url, CancellationToken ct) where T : class
    {
        using var response = await SendAsync(() => http.GetAsync(url, ct));
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<T>(response, ct);
    }

    protected async Task<TResponse> PostAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        using var response = await SendAsync(() => http.PostAsJsonAsync(url, body, ApiJson.Options, ct));
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<TResponse>(response, ct);
    }

    protected async Task PostAsync(string url, CancellationToken ct)
    {
        using var response = await SendAsync(() => http.PostAsync(url, content: null, ct));
        await EnsureSuccessAsync(response, ct);
    }

    protected async Task<TResponse> PutAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        using var response = await SendAsync(() => http.PutAsJsonAsync(url, body, ApiJson.Options, ct));
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<TResponse>(response, ct);
    }

    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            return await send();
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(
                $"Cannot reach the ClinicSuite server at {http.BaseAddress}. Check that it is running and that you are on the clinic network, then try again.",
                statusCode: null, ex);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            throw new ApiException("The ClinicSuite server took too long to answer. Try again in a moment.", statusCode: null, ex);
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct) =>
        await response.Content.ReadFromJsonAsync<T>(ApiJson.Options, ct)
        ?? throw new ApiException("The server sent an empty answer.", response.StatusCode);

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                "You are not allowed to do this. Ask your administrator to add your Windows account to the clinic staff group.",
            HttpStatusCode.NotFound => "That record no longer exists. Reload and try again.",
            _ => await ProblemMessageAsync(response, ct)
                 ?? $"The server could not do this (HTTP {(int)response.StatusCode}). Try again; if it keeps happening, call support.",
        };
        throw new ApiException(message, response.StatusCode);
    }

    /// <summary>
    /// The server answers errors with ProblemDetails (RFC 9457): "detail" holds a broken rule's message, "errors" holds
    /// the fields that failed validation.
    /// </summary>
    private static async Task<string?> ProblemMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var root = problem.RootElement;
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString();
            }
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var first = errors.EnumerateObject().SelectMany(e => e.Value.EnumerateArray()).Select(e => e.GetString()).FirstOrDefault();
                if (!string.IsNullOrEmpty(first))
                {
                    return first;
                }
            }
            return root.TryGetProperty("title", out var title) ? title.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
