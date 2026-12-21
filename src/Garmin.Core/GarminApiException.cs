namespace Garmin.Core;

/// <summary>
/// Thrown when the Garmin API returns a non-success HTTP response or a malformed
/// payload. Request-level transport failures (for example <see cref="HttpRequestException"/>)
/// are not wrapped by Core (decision D004).
/// </summary>
public sealed class GarminApiException : Exception
{
    /// <summary>Creates a new instance.</summary>
    /// <param name="message">Description of the failure, including method, path and status where known.</param>
    /// <param name="statusCode">The HTTP status code observed, or the status of the response that carried a malformed payload.</param>
    /// <param name="errorCode">Optional API-provided error code.</param>
    /// <param name="requestId">Optional API-provided request identifier.</param>
    /// <param name="retryAfter">Optional server-advised retry delay from the <c>Retry-After</c> header.</param>
    public GarminApiException(
        string message,
        int statusCode,
        string? errorCode = null,
        string? requestId = null,
        TimeSpan? retryAfter = null
    )
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        RequestId = requestId;
        RetryAfter = retryAfter;
    }

    /// <summary>The HTTP status code associated with the failure.</summary>
    public int StatusCode { get; }

    /// <summary>Optional API-provided error code.</summary>
    public string? ErrorCode { get; }

    /// <summary>Optional API-provided request identifier.</summary>
    public string? RequestId { get; }

    /// <summary>Optional server-advised retry delay.</summary>
    public TimeSpan? RetryAfter { get; }
}
