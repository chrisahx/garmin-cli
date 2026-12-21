using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Garmin.Core;

namespace Garmin.Tests.Core;

public class GarminAuthClientTests
{
    // T001-TC01: happy-path token exchange — correct request shape and parsed JWT exp.
    [Fact]
    public async Task ExchangeApiKeyAsync_ValidJwt_ReturnsTokenAndSendsApiKeyHeader()
    {
        const long expiresOn = 1893456000; // 2030-01-01T00:00:00Z
        string jwt = CreateJwt(new { sub = "user-1", exp = expiresOn });
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(jwt);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminToken token = await authClient.ExchangeApiKeyAsync("key-abc");

        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/personalapitoken-service/personal-api/personal-api-key/token", request.Uri?.AbsolutePath);
        Assert.Equal("ApiKey key-abc", request.GetHeader("Authorization"));
        Assert.Equal(jwt, token.AccessToken);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(expiresOn), token.ExpiresAt);
        Assert.Equal(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero), token.ExpiresAt);
    }

    // T001-TC02: non-2xx on the token endpoint maps to GarminApiException carrying the status.
    [Fact]
    public async Task ExchangeApiKeyAsync_Unauthorized_ThrowsGarminApiExceptionWithStatus()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"error":"invalid_key"}""", HttpStatusCode.Unauthorized);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("bad"));

        Assert.Equal(401, exception.StatusCode);
        Assert.Contains("401", exception.Message);
    }

    // T001-TC03: malformed token bodies map to GarminApiException, not an unhandled exception.
    [Theory]
    [InlineData("not-a-jwt")]
    [InlineData("header.eyJzdWIiOiJ1c2VyIn0.signature")] // payload without exp
    [InlineData("header.payload")] // wrong segment count
    [InlineData("header.!!!not-base64!!!.signature")] // invalid base64url payload
    public async Task ExchangeApiKeyAsync_MalformedJwt_ThrowsGarminApiException(string body)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(body);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC04: empty/whitespace API key is rejected before any HTTP call.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExchangeApiKeyAsync_EmptyKey_ThrowsArgumentExceptionWithoutHttpRequest(string apiKey)
    {
        using var handler = new FakeHttpMessageHandler();
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<ArgumentException>(() => authClient.ExchangeApiKeyAsync(apiKey));

        Assert.Empty(handler.Requests);
    }

    // T001-TC14 (remediation F1): a payload segment with embedded whitespace is not valid base64url.
    [Fact]
    public async Task ExchangeApiKeyAsync_PayloadWithEmbeddedWhitespace_ThrowsGarminApiException()
    {
        // A permissive decoder ignores the whitespace and would accept this as {"exp":1}.
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText("header.eyJleHAi    OjF9.signature");
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC15 (remediation F1): standard-Base64-only characters (+, /) are not valid base64url.
    [Theory]
    [InlineData("header.eyJleHAiOjE4OTM0NTYwMDAsInoiOiJ+fn4ifQ.signature")] // decodes to {"exp":1893456000,"z":"~~~"}
    [InlineData("header.eyJleHAiOjE4OTM0NTYwMDAsInoiOiI/Pz8ifQ.signature")] // decodes to {"exp":1893456000,"z":"???"}
    public async Task ExchangeApiKeyAsync_PayloadWithStandardBase64Characters_ThrowsGarminApiException(string jwt)
    {
        ArgumentNullException.ThrowIfNull(jwt);
        string payloadSegment = jwt.Split('.')[1];
        Assert.True(
            payloadSegment.Contains('+') || payloadSegment.Contains('/'),
            "Fixture must exercise standard-Base64-only characters.");

        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(jwt);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC16 (remediation F1): a nonnumeric exp claim is malformed even when the payload is valid base64url.
    [Theory]
    [InlineData("""{"exp":"1893456000"}""")]
    [InlineData("""{"exp":true}""")]
    public async Task ExchangeApiKeyAsync_NonNumericExp_ThrowsGarminApiException(string payloadJson)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(CreateJwtWithRawPayload(payloadJson));
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC17 (remediation F1 guard): a valid base64url payload containing '-' and '_' must still be accepted.
    [Fact]
    public async Task ExchangeApiKeyAsync_PayloadWithUrlSafeCharacters_ReturnsToken()
    {
        const string payloadJson = """{"exp":1893456000,"z":"~~~???"}""";
        string jwt = CreateJwtWithRawPayload(payloadJson);
        string payloadSegment = jwt.Split('.')[1];
        Assert.Contains('-', payloadSegment);
        Assert.Contains('_', payloadSegment);

        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(jwt);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminToken token = await authClient.ExchangeApiKeyAsync("k");

        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1893456000), token.ExpiresAt);
    }

    // T001-TC18 (remediation F2a): a non-success status must surface as GarminApiException even when the error body fails to buffer.
    [Fact]
    public async Task ExchangeApiKeyAsync_ErrorBodyBufferingFailure_ThrowsGarminApiExceptionWithStatus()
    {
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new FailingContent() });
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("k"));

        Assert.Equal(401, exception.StatusCode);
        Assert.Contains("401", exception.Message);
    }

    // T001-TC21 (remediation F3): malformed-token exceptions carry method/path/status but never credential material.
    [Fact]
    public async Task ExchangeApiKeyAsync_MalformedJwt_ExceptionMessageIncludesRequestContextWithoutSecrets()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText("not-a-jwt");
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("secret-api-key"));

        Assert.Contains("POST", exception.Message);
        Assert.Contains("/personalapitoken-service/personal-api/personal-api-key/token", exception.Message);
        Assert.Contains("200", exception.Message);
        Assert.DoesNotContain("secret-api-key", exception.Message);
        Assert.DoesNotContain("not-a-jwt", exception.Message);
    }

    // T001-TC22 (remediation F4): GarminToken's string representation must never expose the bearer token.
    [Fact]
    public void GarminTokenToString_RedactsAccessToken()
    {
        GarminToken token = new("secret-bearer-value", DateTimeOffset.FromUnixTimeSeconds(1893456000));

        string representation = token.ToString();

        Assert.False(string.IsNullOrWhiteSpace(representation));
        Assert.DoesNotContain("secret-bearer-value", representation);
    }

    // T001-TC24 (remediation R2): a JSON envelope wrapping a JWT must be rejected, not accepted as a bearer token.
    [Fact]
    public async Task ExchangeApiKeyAsync_JsonWrappedJwt_ThrowsGarminApiException()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText("""{"token":"h.eyJleHAiOjE4OTM0NTYwMDB9.s"}""");
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC25 (remediation R2): a quoted JWT must be rejected — the quotes are not part of the compact token.
    [Fact]
    public async Task ExchangeApiKeyAsync_QuotedJwt_ThrowsGarminApiException()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText("\"h.eyJleHAiOjE4OTM0NTYwMDB9.s\"");
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC26 (remediation R2): malformed outer (header or signature) segments must be rejected.
    [Theory]
    [InlineData("h@der.eyJleHAiOjE4OTM0NTYwMDB9.s")] // invalid character in the header segment
    [InlineData("h.eyJleHAiOjE4OTM0NTYwMDB9.s!g")] // invalid character in the signature segment
    public async Task ExchangeApiKeyAsync_MalformedOuterSegment_ThrowsGarminApiException(string jwt)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(jwt);
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        await Assert.ThrowsAsync<GarminApiException>(() => authClient.ExchangeApiKeyAsync("k"));
    }

    // T001-TC28 (remediation N1): a malformed property name in the payload must map to GarminApiException, not leak.
    [Theory]
    [InlineData("""{"\uD800":1}""")]
    [InlineData("""{"exp":1893456000,"\uD800":1}""")]
    public async Task ExchangeApiKeyAsync_MalformedPayloadPropertyName_ThrowsGarminApiException(string payloadJson)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(CreateJwtWithRawPayload(payloadJson));
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("k"));

        Assert.Equal(200, exception.StatusCode);
        Assert.Contains("/personalapitoken-service/personal-api/personal-api-key/token", exception.Message);
        Assert.Contains("200", exception.Message);
    }

    // T001-TC29 (remediation N2): a payload containing invalid UTF-8 must be rejected, not accepted.
    [Fact]
    public async Task ExchangeApiKeyAsync_PayloadWithInvalidUtf8_ThrowsGarminApiException()
    {
        byte[] payload = Encoding.UTF8.GetBytes("""{"exp":1893456000,"x":"!"}""");
        for (int i = 0; i < payload.Length; i++)
        {
            if (payload[i] == (byte)'!')
            {
                payload[i] = 0xff;
                break;
            }
        }

        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueText(CreateJwtWithRawPayloadBytes(payload));
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("k"));

        Assert.Equal(200, exception.StatusCode);
        Assert.Contains("/personalapitoken-service/personal-api/personal-api-key/token", exception.Message);
        Assert.Contains("200", exception.Message);
    }

    // T001-TC30 (remediation B1): a gzip decompression failure must not mask the known 401 status or Retry-After.
    [Fact]
    public async Task ExchangeApiKeyAsync_GZipDecompressionFailure_ThrowsGarminApiExceptionWithStatusAndRetryAfter()
    {
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        var response = new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new FailingGZipContent(),
        };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        handler.EnqueueResponse(response);
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var authClient = new GarminAuthClient(httpClient);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(
            () => authClient.ExchangeApiKeyAsync("k"));

        Assert.Equal(401, exception.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
        Assert.Contains("401", exception.Message);
        Assert.Single(handler.Requests);
    }

    private static string CreateJwtWithRawPayload(string payloadJson)
    {
        return CreateJwtWithRawPayloadBytes(Encoding.UTF8.GetBytes(payloadJson));
    }

    private static string CreateJwtWithRawPayloadBytes(byte[] payloadBytes)
    {
        string encoded = Convert.ToBase64String(payloadBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return $"header.{encoded}.signature";
    }

    private static string CreateJwt(object payload)
    {
        return $"{EncodeSegment(new { alg = "none", typ = "JWT" })}.{EncodeSegment(payload)}.signature";
    }

    private static string EncodeSegment(object value)
    {
        string json = JsonSerializer.Serialize(value);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
