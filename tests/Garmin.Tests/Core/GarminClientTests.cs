using System.Net;
using System.Net.Http.Headers;
using Garmin.Core;

namespace Garmin.Tests.Core;

public class GarminClientTests
{
    private const string ProbePath = "/activity-service/activity/activityTypes/simple";

    // T001-TC05: a fresh token per request, with Bearer + Accept headers on every request.
    [Fact]
    public async Task GetAsync_ObtainsFreshTokenPerRequestAndSendsBearerAndAcceptHeaders()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        await client.Transport.GetAsync<List<string>>(ProbePath);
        await client.Transport.GetAsync<List<string>>(ProbePath);

        Assert.Equal(2, tokenProvider.CallCount);
        Assert.Equal(2, handler.Requests.Count);
        foreach (CapturedRequest request in handler.Requests)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("Bearer tok-1", request.GetHeader("Authorization"));
            Assert.Equal("application/json", request.GetHeader("Accept"));
        }
    }

    // T001-TC06: 429 with Retry-After maps to GarminApiException carrying the delay; no retry.
    [Fact]
    public async Task GetAsync_RateLimited_ThrowsWithStatusCodeAndRetryAfterWithoutRetry()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        var response = new HttpResponseMessage((HttpStatusCode)429)
        {
            Content = new StringContent("""{"error":"too_many_requests"}"""),
        };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        handler.EnqueueResponse(response);
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
        Assert.Contains("429", exception.Message);
        Assert.Single(handler.Requests);
    }

    // T001-TC06 (second scenario): plain 403 maps to GarminApiException with its status.
    [Fact]
    public async Task GetAsync_Forbidden_ThrowsWithStatusCode()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"error":"forbidden"}""", HttpStatusCode.Forbidden);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(403, exception.StatusCode);
        Assert.Null(exception.RetryAfter);
        Assert.Single(handler.Requests);
    }

    // T001-TC11 (added): the caller cancellation token propagates to the request.
    [Fact]
    public async Task GetAsync_CancelledToken_PropagatesCancellation()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath, cancellationTokenSource.Token)
        );
    }

    // T001-TC12 (added): the raw-content helper returns non-JSON payload bytes with bearer auth.
    [Fact]
    public async Task GetBytesAsync_ReturnsRawContentWithBearerHeader()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        byte[] expected = [0x50, 0x4B, 0x03, 0x04, 0xFF];
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueBytes(expected);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        byte[] actual = await client.Transport.GetBytesAsync("/download-service/files/activity/123");

        Assert.Equal(expected, actual);
        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal("Bearer tok-1", request.GetHeader("Authorization"));
    }

    // T001-TC13 (added): best-effort error fields from a JSON error body populate the exception.
    [Fact]
    public async Task GetAsync_JsonErrorBody_PopulatesErrorCodeAndRequestId()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"errorCode":"bad_request","requestId":"req-9"}""", HttpStatusCode.BadRequest);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(400, exception.StatusCode);
        Assert.Equal("bad_request", exception.ErrorCode);
        Assert.Equal("req-9", exception.RequestId);
    }

    // T001-TC19 (remediation F2a): a client request must retain status and Retry-After even when the error body fails to buffer.
    [Fact]
    public async Task GetAsync_ErrorBodyBufferingFailure_ThrowsWithStatusCodeAndRetryAfter()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        var response = new HttpResponseMessage((HttpStatusCode)429) { Content = new FailingContent() };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        handler.EnqueueResponse(response);
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
        Assert.Contains("429", exception.Message);
        Assert.Single(handler.Requests);
    }

    // T001-TC20 (remediation F2b): an unpaired surrogate in an optional error field must not mask the status.
    [Fact]
    public async Task GetAsync_UnpairedSurrogateErrorField_ThrowsWithStatusCodeAndSkipsMalformedField()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"errorCode":"\uD800","requestId":"req-9"}""", HttpStatusCode.BadRequest);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(400, exception.StatusCode);
        Assert.Null(exception.ErrorCode);
        Assert.Equal("req-9", exception.RequestId);
        Assert.Contains("400", exception.Message);
    }

    // T001-TC23 (remediation R1): a malformed JSON property name must not mask status, Retry-After, or valid fields.
    [Fact]
    public async Task GetAsync_MalformedErrorPropertyName_ThrowsWithStatusCodeAndRetainsValidFields()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        var response = new HttpResponseMessage((HttpStatusCode)429)
        {
            Content = new StringContent("""{"\uD800":"ignored","requestId":"req-9"}"""),
        };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        handler.EnqueueResponse(response);
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
        Assert.Equal("req-9", exception.RequestId);
    }

    // T001-TC27 (added, reviewer-suggested): each request uses the provider's most recently returned token (D002/D003).
    [Fact]
    public async Task GetAsync_UsesRotatingProviderTokenPerRequest()
    {
        var tokenProvider = new RotatingTokenProvider("tok-1", "tok-2");
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        await client.Transport.GetAsync<List<string>>(ProbePath);
        await client.Transport.GetAsync<List<string>>(ProbePath);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal("Bearer tok-1", handler.Requests[0].GetHeader("Authorization"));
        Assert.Equal("Bearer tok-2", handler.Requests[1].GetHeader("Authorization"));
    }

    // T001-TC10 (added): public constructors reject null dependencies.
    [Fact]
    public void Constructor_NullArguments_ThrowsArgumentNullException()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        using var httpClient = handler.CreateClient();

        Assert.Throws<ArgumentNullException>(() => new GarminClient(null!, tokenProvider));
        Assert.Throws<ArgumentNullException>(() => new GarminClient(httpClient, null!));
        Assert.Throws<ArgumentNullException>(() => new GarminAuthClient(null!));
    }

    // T001-TC31 (remediation B1): a gzip decompression failure must not mask the known 429 status or Retry-After.
    [Fact]
    public async Task GetAsync_GZipDecompressionFailure_ThrowsWithStatusCodeAndRetryAfter()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
        var response = new HttpResponseMessage((HttpStatusCode)429) { Content = new FailingGZipContent() };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        handler.EnqueueResponse(response);
#pragma warning restore CA2000
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
        Assert.Contains("429", exception.Message);
        Assert.Single(handler.Requests);
    }

    // T001-TC32 (remediation S1 hardening): a large error body is truncated in the exception message
    // while structured fields are still extracted from the full body.
    [Fact]
    public async Task GetAsync_LargeErrorBody_TruncatesMessageButRetainsStructuredFields()
    {
        var tokenProvider = new MockTokenProvider("tok-1");
        using var handler = new FakeHttpMessageHandler();
        string padding = new string('x', 2000);
        string largeBody = $$"""{"errorCode":"bad_request","requestId":"req-9","detail":"{{padding}}"}""";
        handler.EnqueueJson(largeBody, HttpStatusCode.BadRequest);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, tokenProvider);

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.Transport.GetAsync<List<string>>(ProbePath)
        );

        Assert.Equal(400, exception.StatusCode);
        Assert.Equal("bad_request", exception.ErrorCode);
        Assert.Equal("req-9", exception.RequestId);
        Assert.Contains("bad_request", exception.Message);
        Assert.DoesNotContain(padding, exception.Message);
        Assert.Contains("[truncated]", exception.Message);
        Assert.Single(handler.Requests);
    }
}

internal sealed class MockTokenProvider(string token) : IGarminTokenProvider
{
    public int CallCount { get; private set; }

    public ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        CallCount++;
        return ValueTask.FromResult(token);
    }
}

internal sealed class RotatingTokenProvider(params string[] tokens) : IGarminTokenProvider
{
    private int _index;

    public ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(tokens[_index++ % tokens.Length]);
    }
}
