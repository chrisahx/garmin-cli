using System.Net.Http.Headers;
using System.Text.Json;

namespace Garmin.Core;

/// <summary>
/// Shared request plumbing for <see cref="GarminClient"/> domain operations:
/// bearer authorization from the token provider on every request, JSON web-default
/// serialization, and non-success mapping to <see cref="GarminApiException"/>.
/// Core never sets <see cref="HttpClient.BaseAddress"/> (decision D005).
/// </summary>
internal sealed class GarminTransport
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly IGarminTokenProvider _tokenProvider;

    internal GarminTransport(HttpClient httpClient, IGarminTokenProvider tokenProvider)
    {
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
    }

    /// <summary>Performs an authenticated GET and deserializes the JSON response into <typeparamref name="T"/>.</summary>
    internal async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        using var request = await CreateAuthorizedGetAsync(path, cancellationToken);
        using var response = await SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await MapErrorResponseAsync(response, HttpMethod.Get, path, cancellationToken);
        }

        Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return (await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken))!;
    }

    /// <summary>Performs an authenticated GET and returns the raw response content (non-JSON payloads, e.g. file downloads).</summary>
    internal async Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        using var request = await CreateAuthorizedGetAsync(path, cancellationToken);
        using var response = await SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await MapErrorResponseAsync(response, HttpMethod.Get, path, cancellationToken);
        }

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    /// <summary>Builds a GET carrying Accept: application/json and a freshly obtained bearer token (no caching, D002/D003).</summary>
    private async Task<HttpRequestMessage> CreateAuthorizedGetAsync(string path, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        string accessToken = await _tokenProvider.GetAccessTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    /// <summary>Sends the request with a per-request deadline linked from HttpClient.Timeout and the caller token.</summary>
    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (_httpClient.Timeout > TimeSpan.Zero)
        {
            deadline.CancelAfter(_httpClient.Timeout);
        }

        return await _httpClient.SendAsync(request, deadline.Token);
    }

    /// <summary>Maps a non-success response to <see cref="GarminApiException"/>, capturing the body and Retry-After best-effort.</summary>
    internal static async Task<GarminApiException> MapErrorResponseAsync(
        HttpResponseMessage response,
        HttpMethod method,
        string path,
        CancellationToken cancellationToken)
    {
        string? body = await TryReadBodyAsync(response, cancellationToken);
        string message = $"{method.Method} {path} returned HTTP {(int)response.StatusCode}";
        if (!string.IsNullOrWhiteSpace(body))
        {
            message += $": {body.Trim()}";
        }

        (string? ErrorCode, string? RequestId) errorFields = ExtractErrorFields(body);
        return new GarminApiException(
            message,
            (int)response.StatusCode,
            errorCode: errorFields.ErrorCode,
            requestId: errorFields.RequestId,
            retryAfter: GetRetryAfter(response));
    }

    private static async Task<string?> TryReadBodyAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.Content is null)
        {
            return null;
        }

        try
        {
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception exception) when (IsBodyReadFailure(exception))
        {
            return null;
        }
    }

    /// <summary>Body-read failures that must not mask the underlying non-success response.</summary>
    private static bool IsBodyReadFailure(Exception exception)
    {
        return exception is HttpRequestException
            or InvalidOperationException
            or ObjectDisposedException
            or OperationCanceledException;
    }

    private static TimeSpan? GetRetryAfter(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter is not { } retryAfter)
        {
            return null;
        }

        if (retryAfter.Delta is { } delta)
        {
            return delta;
        }

        return retryAfter.Date is { } date
            ? TimeSpan.FromMilliseconds(Math.Max(0, (date - DateTimeOffset.UtcNow).TotalMilliseconds))
            : null;
    }

    /// <summary>Best-effort extraction of error fields the API may provide; the error body shape is not documented.</summary>
    private static (string? ErrorCode, string? RequestId) ExtractErrorFields(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return (null, null);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            JsonElement root = document.RootElement;
            return (FindStringProperty(root, "errorCode"), FindStringProperty(root, "requestId"));
        }
        catch (JsonException)
        {
            // Best-effort capture: the error body is not JSON.
            return (null, null);
        }
    }

    /// <summary>Finds the first string-valued property with the given name (case-insensitive).</summary>
    private static string? FindStringProperty(JsonElement root, string propertyName)
    {
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.String)
            {
                return property.Value.GetString();
            }
        }

        return null;
    }
}
