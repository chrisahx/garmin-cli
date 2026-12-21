using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Garmin.Core;

/// <summary>A bearer token minted from a Garmin personal API key, with its expiration.</summary>
/// <param name="AccessToken">The raw JWT bearer token.</param>
/// <param name="ExpiresAt">Token expiration parsed from the JWT <c>exp</c> claim (UTC).</param>
public sealed record GarminToken(string AccessToken, DateTimeOffset ExpiresAt)
{
    /// <summary>Returns a representation that never exposes the bearer token.</summary>
    public override string ToString() => $"GarminToken {{ ExpiresAt = {ExpiresAt:O} }}";
}

/// <summary>
/// Exchanges a Garmin personal API key for a bearer token (decision D003).
/// The client posts to the token endpoint with the <c>ApiKey</c> authorization
/// scheme only; it never uses an <see cref="IGarminTokenProvider"/>.
/// </summary>
public sealed class GarminAuthClient
{
    internal const string TokenPath = "/personalapitoken-service/personal-api/personal-api-key/token";

    /// <summary>Strict UTF-8 decoder that throws on invalid byte sequences instead of replacing them.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true
    );

    private readonly HttpClient _httpClient;

    /// <summary>Creates a new instance.</summary>
    /// <param name="httpClient">Host-supplied HTTP client; its <see cref="HttpClient.BaseAddress"/> must target the Garmin API.</param>
    public GarminAuthClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    /// <summary>Exchanges the personal API key for a bearer token.</summary>
    /// <param name="apiKey">The personal API key.</param>
    /// <param name="cancellationToken">Propagates notification that operations should be canceled.</param>
    /// <returns>The minted token and its expiration.</returns>
    /// <exception cref="ArgumentException">The API key is null, empty or whitespace.</exception>
    /// <exception cref="GarminApiException">The endpoint returned a non-success status or a malformed token.</exception>
    public async Task<GarminToken> ExchangeApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        using var request = new HttpRequestMessage(HttpMethod.Post, TokenPath);
        request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", apiKey);

        using var deadline = GarminTransport.CreateDeadlineSource(_httpClient, cancellationToken);
        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            deadline.Token
        );
        if (!response.IsSuccessStatusCode)
        {
            throw await GarminTransport.MapErrorResponseAsync(response, HttpMethod.Post, TokenPath, deadline.Token);
        }

        string accessToken = (await response.Content.ReadAsStringAsync(deadline.Token)).Trim();
        return new GarminToken(accessToken, ParseExpiresAt(accessToken, (int)response.StatusCode));
    }

    /// <summary>Returns the JWT <c>exp</c> claim without verifying the signature (mirrors the official client).</summary>
    private static DateTimeOffset ParseExpiresAt(string accessToken, int statusCode)
    {
        string[] segments = accessToken.Split('.');
        if (!HasCompactTokenStructure(segments))
        {
            throw MalformedToken(statusCode);
        }

        byte[] payload = DecodePayload(segments[1], statusCode);
        return ReadExp(payload, statusCode);
    }

    /// <summary>
    /// True when the segments form the compact JWT structure: three non-empty segments whose
    /// outer (header and signature) segments use the base64url alphabet.
    /// </summary>
    private static bool HasCompactTokenStructure(string[] segments)
    {
        return segments.Length == 3
            && segments[0].Length > 0
            && segments[2].Length > 0
            && IsBase64UrlSegment(segments[0])
            && IsBase64UrlSegment(segments[2]);
    }

    /// <summary>Decodes the base64url payload segment of a JWT, rejecting non-base64url characters and invalid UTF-8.</summary>
    private static byte[] DecodePayload(string payloadSegment, int statusCode)
    {
        if (!IsBase64UrlSegment(payloadSegment))
        {
            throw MalformedToken(statusCode);
        }

        try
        {
            byte[] payload = Convert.FromBase64String(ToBase64(payloadSegment));

            // JsonDocument.Parse does not validate UTF-8 inside string content; decode strictly
            // here so payloads with invalid bytes are rejected instead of partially accepted.
            StrictUtf8.GetString(payload);
            return payload;
        }
        catch (FormatException)
        {
            throw MalformedToken(statusCode);
        }
        catch (DecoderFallbackException)
        {
            throw MalformedToken(statusCode);
        }
    }

    /// <summary>True when every character belongs to the unpadded base64url alphabet used by JWT (RFC 4648 section 5).</summary>
    private static bool IsBase64UrlSegment(string segment)
    {
        foreach (char character in segment)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the numeric <c>exp</c> claim (Unix seconds) from a decoded JWT payload.</summary>
    private static DateTimeOffset ReadExp(byte[] payload, int statusCode)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(payload);
            if (TryReadInt64Claim(document.RootElement, "exp", out long expiresOn))
            {
                return DateTimeOffset.FromUnixTimeSeconds(expiresOn);
            }
        }
        catch (JsonException)
        {
            throw MalformedToken(statusCode);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw MalformedToken(statusCode);
        }
        catch (InvalidOperationException)
        {
            // TryGetProperty can throw while decoding escaped property names (e.g. lone-surrogate
            // escapes); treat it as a malformed payload like the other parse failures.
            throw MalformedToken(statusCode);
        }

        throw MalformedToken(statusCode);
    }

    /// <summary>Reads an integer claim from a JSON object element, requiring object shape, presence, numeric kind and int64 range.</summary>
    private static bool TryReadInt64Claim(JsonElement element, string propertyName, out long value)
    {
        value = 0;
        return element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt64(out value);
    }

    private static GarminApiException MalformedToken(int statusCode)
    {
        return new GarminApiException(
            $"POST {TokenPath} returned HTTP {statusCode}: the token endpoint did not return a JWT with an exp claim.",
            statusCode
        );
    }

    /// <summary>Converts a base64url segment to standard base64 with padding.</summary>
    private static string ToBase64(string base64Url)
    {
        string base64 = base64Url.Replace('-', '+').Replace('_', '/');
        return base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
    }
}
