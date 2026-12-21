namespace Garmin.Cli.Output;

/// <summary>
/// Stable error <c>code</c> values of the JSON failure contract (D013). The table below is the
/// documented mapping between exception classes and exit codes; builders may refine names only
/// by recording the change here and in the class documentation.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><c>auth_required</c> (exit 3) — <see cref="Auth.LoginRequiredException"/>: not signed in.</description></item>
/// <item><description><c>auth_failed</c> (exit 3) — <see cref="Garmin.Core.GarminApiException"/> with HTTP 401/403.</description></item>
/// <item><description><c>invalid_argument</c> (exit 2) — <see cref="InvalidArgumentsException"/> (default) and Spectre parse/runtime errors.</description></item>
/// <item><description><c>missing_api_key</c> (exit 2) — <see cref="InvalidArgumentsException"/> for a missing personal API key.</description></item>
/// <item><description><c>invalid_encryption_key</c> (exit 2) — <see cref="Auth.InvalidEncryptionKeyException"/>.</description></item>
/// <item><description><c>api_error</c> (exit 1) — other <see cref="Garmin.Core.GarminApiException"/> statuses.</description></item>
/// <item><description><c>transport_error</c> (exit 1) — <see cref="HttpRequestException"/>.</description></item>
/// <item><description><c>cancelled</c> (exit 1) — <see cref="OperationCanceledException"/> (Ctrl+C).</description></item>
/// <item><description><c>local_error</c> (exit 1) — everything else (local state, locking, unexpected).</description></item>
/// </list>
/// </remarks>
internal static class CliErrorCodes
{
    internal const string InvalidArgument = "invalid_argument";
    internal const string MissingApiKey = "missing_api_key";
    internal const string InvalidEncryptionKey = "invalid_encryption_key";
    internal const string AuthRequired = "auth_required";
    internal const string AuthFailed = "auth_failed";
    internal const string ApiError = "api_error";
    internal const string TransportError = "transport_error";
    internal const string Cancelled = "cancelled";
    internal const string LocalError = "local_error";
}
