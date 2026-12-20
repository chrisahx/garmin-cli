using System.Net;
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
