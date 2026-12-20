using System.IO.Compression;
using System.Net;
using System.Text;

namespace Garmin.Tests;

/// <summary>
/// Fake HTTP handler that records every request and replays scripted responses.
/// Used by all Garmin.Core tests; no test performs real network I/O.
/// </summary>
public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _scriptedResponses = new();

    /// <summary>All requests received so far, in order.</summary>
    public List<CapturedRequest> Requests { get; } = [];

    /// <summary>Scripts the next response returned to the client.</summary>
    public void EnqueueResponse(HttpResponseMessage response)
    {
        _scriptedResponses.Enqueue(response);
    }

    /// <summary>
    /// Creates an HttpClient wired to this handler with the default Garmin base address;
    /// mirrors the host-owned HttpClient/BaseAddress arrangement of decision D005.
    /// Disposing the client disposes this handler.
    /// </summary>
    public HttpClient CreateClient()
    {
        return new HttpClient(this)
        {
            BaseAddress = new Uri("https://personal.connectapi.garmin.com"),
        };
    }

    /// <summary>Scripts a JSON response with the given status code.</summary>
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them.
    public void EnqueueJson(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        EnqueueResponse(
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
    }

    /// <summary>Scripts a plain-text response with the given status code.</summary>
    public void EnqueueText(string text, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        EnqueueResponse(
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(text, Encoding.UTF8, "text/plain"),
            });
    }
    /// <summary>Scripts a raw binary response with the given status code.</summary>
    public void EnqueueBytes(byte[] content, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        EnqueueResponse(
            new HttpResponseMessage(statusCode)
            {
                Content = new ByteArrayContent(content),
            });
    }
#pragma warning restore CA2000

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string? body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(
            header => header.Key,
            header => header.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);
        Requests.Add(new CapturedRequest(request.Method, request.RequestUri, headers, body));

        if (_scriptedResponses.Count == 0)
        {
            throw new InvalidOperationException(
                "FakeHttpMessageHandler has no scripted response queued for this request.");
        }

        return _scriptedResponses.Dequeue();
    }
}

/// <summary>An immutable snapshot of a request captured by <see cref="FakeHttpMessageHandler"/>.</summary>
public sealed class CapturedRequest
{
    /// <summary>Creates a new instance.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="uri">The absolute request URI.</param>
    /// <param name="headers">Request headers, keyed by name (case-insensitive).</param>
    /// <param name="body">The request body, if any.</param>
    public CapturedRequest(HttpMethod method, Uri? uri, IReadOnlyDictionary<string, string[]> headers, string? body)
    {
        Method = method;
        Uri = uri;
        Headers = headers;
        Body = body;
    }

    /// <summary>The HTTP method.</summary>
    public HttpMethod Method { get; }

    /// <summary>The absolute request URI.</summary>
    public Uri? Uri { get; }

    /// <summary>Request headers, keyed by name (case-insensitive).</summary>
    public IReadOnlyDictionary<string, string[]> Headers { get; }

    /// <summary>The request body, if any.</summary>
    public string? Body { get; }

    /// <summary>Gets the first value of the named header, or <c>null</c> when absent.</summary>
    public string? GetHeader(string name)
    {
        return Headers.TryGetValue(name, out var values) ? values.FirstOrDefault() : null;
    }
}

/// <summary>
/// Content that always fails to serialize, modeling a response body that cannot be
/// buffered or read (for example a connection reset while the body is copied).
/// </summary>
public sealed class FailingContent : HttpContent
{
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        throw new IOException("Simulated response-body failure.");
    }

    protected override bool TryComputeLength(out long length)
    {
        length = -1;
        return false;
    }
}

/// <summary>
/// Content that fails during gzip decompression, modeling a response body whose compressed
/// data is malformed (for example a truncated or non-gzip payload). Mirrors the orchestrator's
/// gzip-probe fixture: decompressing non-gzip bytes throws System.IO.InvalidDataException,
/// which derives from SystemException rather than IOException.
/// </summary>
public sealed class FailingGZipContent : HttpContent
{
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        byte[] notGzip = "not gzip at all"u8.ToArray();
        using var source = new MemoryStream(notGzip);
        using var gzip = new GZipStream(source, CompressionMode.Decompress, leaveOpen: true);
        await gzip.CopyToAsync(stream); // throws System.IO.InvalidDataException on non-gzip input
    }

    protected override bool TryComputeLength(out long length)
    {
        length = -1;
        return false;
    }
}
