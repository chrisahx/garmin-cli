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
    // Lenient Garmin timestamp binding at the single response chokepoint (issue #3): every
    // DateTimeOffset? property in every payload inherits the converter's rules.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new LenientDateTimeOffsetConverter() },
    };

    /// <summary>
    /// Upper bound on the raw error body appended to the exception message; structured fields
    /// are still extracted from the full body.
    /// </summary>
    private const int MaxErrorBodyInMessage = 512;

    private readonly HttpClient _httpClient;
    private readonly IGarminTokenProvider _tokenProvider;

    internal GarminTransport(HttpClient httpClient, IGarminTokenProvider tokenProvider)
    {
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
    }

    /// <summary>Performs an authenticated GET and deserializes the JSON response into <typeparamref name="T"/>.</summary>
    internal Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        return SendAuthorizedGetAsync(path, cancellationToken, async (response, deadlineToken) =>
        {
            Stream stream = await response.Content.ReadAsStreamAsync(deadlineToken);
            return (await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, deadlineToken))!;
        });
    }

    /// <summary>Returns null only for HTTP 204; otherwise requires a JSON result.</summary>
    internal Task<T?> GetOptionalAsync<T>(string path, CancellationToken cancellationToken = default)
        where T : class
    {
        return SendAuthorizedGetAsync<T?>(path, cancellationToken, async (response, deadlineToken) =>
        {
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return null;
            }

            Stream stream = await response.Content.ReadAsStreamAsync(deadlineToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, deadlineToken)
                ?? throw new JsonException("Expected a non-null JSON response.");
        });
    }

    /// <summary>Performs an authenticated GET and returns the raw response content (non-JSON payloads, e.g. file downloads).</summary>
    internal Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        return SendAuthorizedGetAsync(path, cancellationToken, async (response, deadlineToken) =>
            await response.Content.ReadAsByteArrayAsync(deadlineToken)
        );
    }

    /// <summary>
    /// Sends an authenticated GET under the per-request deadline and maps a non-success response to
    /// <see cref="GarminApiException"/>; <paramref name="consumeAsync"/> reads the content while the
    /// deadline and response are still alive.
    /// </summary>
    private async Task<TResult> SendAuthorizedGetAsync<TResult>(
        string path,
        CancellationToken cancellationToken,
        Func<HttpResponseMessage, CancellationToken, Task<TResult>> consumeAsync
    )
    {
        using var request = await CreateAuthorizedGetAsync(path, cancellationToken);
        using var deadline = CreateDeadlineSource(_httpClient, cancellationToken);
        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            deadline.Token
        );
        if (!response.IsSuccessStatusCode)
        {
            throw await MapErrorResponseAsync(response, HttpMethod.Get, path, deadline.Token);
        }

        return await consumeAsync(response, deadline.Token);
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

    /// <summary>Creates a per-request deadline linked from HttpClient.Timeout and the caller token.</summary>
    internal static CancellationTokenSource CreateDeadlineSource(
        HttpClient httpClient,
        CancellationToken cancellationToken
    )
    {
        CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (httpClient.Timeout > TimeSpan.Zero)
        {
            deadline.CancelAfter(httpClient.Timeout);
        }

        return deadline;
    }

    /// <summary>Maps a non-success response to <see cref="GarminApiException"/>, capturing the body and Retry-After best-effort.</summary>
    internal static async Task<GarminApiException> MapErrorResponseAsync(
        HttpResponseMessage response,
        HttpMethod method,
        string path,
        CancellationToken cancellationToken
    )
    {
        string? body = await TryReadBodyAsync(response, cancellationToken);
        string message = $"{method.Method} {path} returned HTTP {(int)response.StatusCode}";
        if (!string.IsNullOrWhiteSpace(body))
        {
            string trimmedBody = body.Trim();
            message +=
                trimmedBody.Length <= MaxErrorBodyInMessage
                    ? $": {trimmedBody}"
                    : $": {trimmedBody[..MaxErrorBodyInMessage]}...[truncated]";
        }

        (string? ErrorCode, string? RequestId) errorFields = ExtractErrorFields(body);
        return new GarminApiException(
            message,
            (int)response.StatusCode,
            errorCode: errorFields.ErrorCode,
            requestId: errorFields.RequestId,
            retryAfter: GetRetryAfter(response)
        );
    }

    private static async Task<string?> TryReadBodyAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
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
        return exception
            is HttpRequestException
                or InvalidOperationException
                or ObjectDisposedException
                or IOException
                or InvalidDataException // derives from SystemException, not IOException (e.g. gzip decompression failure)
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
            try
            {
                if (
                    string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String
                )
                {
                    return property.Value.GetString();
                }
            }
            catch (InvalidOperationException)
            {
                // Malformed UTF-16 (e.g. an unpaired surrogate escape) parses but cannot be
                // materialized; skip this optional property instead of masking the API failure.
            }
        }

        return null;
    }
}
